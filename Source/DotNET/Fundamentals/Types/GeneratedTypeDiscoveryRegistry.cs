// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace Cratis.Types;

/// <summary>
/// Holds compile-time generated type discovery providers registered by consuming assemblies.
/// </summary>
public static class GeneratedTypeDiscoveryRegistry
{
    static readonly Lock _gate = new();
    static readonly List<ProviderRegistration> _providers = [];

    /// <summary>Keeps each collectible provider alive with its declaring assembly, not with the registry.</summary>
    static readonly ConditionalWeakTable<Assembly, List<ICanProvideAssembliesForDiscovery>> _collectibleProviders = [];

    /// <summary>
    /// The assemblies a completed walk processed, held by weak keys: an assembly in a collectible AssemblyLoadContext
    /// must stay collectible once a walk has processed it, and its entry goes away with it. The value refers back to nothing.
    /// </summary>
    static readonly ConditionalWeakTable<Assembly, object> _assembliesProcessedByClosureWalk = [];
    static readonly object _processed = new();
    static long _providerRevision;

    /// <summary>
    /// Gets the currently registered providers.
    /// </summary>
    public static IEnumerable<ICanProvideAssembliesForDiscovery> Providers => GetProviderSnapshot(out _);

    /// <summary>
    /// Registers a generated provider.
    /// </summary>
    /// <param name="provider">The provider to register.</param>
    public static void Register(ICanProvideAssembliesForDiscovery provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        var providerType = provider.GetType();
        var assembly = providerType.Assembly;
        var collectible = assembly.IsCollectible;
        lock (_gate)
        {
            if (_providers.Exists(registration => registration.Provider?.GetType() == providerType))
            {
                return;
            }

            if (collectible)
            {
                _collectibleProviders.GetOrCreateValue(assembly).Add(provider);
            }

            _providers.Add(new ProviderRegistration(provider, collectible));
            _providerRevision++;
        }
    }

    /// <summary>
    /// Ensures every generated provider reachable through the assembly reference closure has been registered.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A generated provider registers itself from a <c language="csharp">[ModuleInitializer]</c> in the assembly that
    /// declares it. Under JIT, a module constructor runs only when the runtime first needs that assembly -
    /// which for a referenced assembly nothing has touched yet is never.
    /// <see cref="Assembly.Load(AssemblyName)"/> does not run one either. So this walks the reference
    /// closure from the loaded assemblies and the entry assembly, resolves references in the requesting
    /// assembly's load context, and runs each module constructor explicitly. An assembly that cannot
    /// be loaded is skipped rather than thrown on: the closure of a real application names assemblies
    /// that are genuinely absent at runtime. A module initializer that itself throws is not swallowed -
    /// it propagates, and because the runtime caches a failed type initialization, every later call throws
    /// the same way.
    /// </para>
    /// <para>
    /// NativeAOT runs all compiled module initializers before Main, so after startup the registry is complete
    /// and no reference walk is needed. An assembly contributing only through reflection and never referenced
    /// from compiled code may be trimmed: generated registration does not root its own assembly. Root such
    /// assemblies explicitly with <c language="xml">TrimmerRootAssembly</c> or <see cref="DynamicDependencyAttribute"/>;
    /// no reference walk can recover an assembly removed by trimming.
    /// </para>
    /// <para>
    /// Safe to call repeatedly and from several threads at once. Module constructors run once per
    /// process and <see cref="Register"/> deduplicates by provider type, so a repeated call cannot
    /// double-register; a call that finds no assembly the previous walk had not already processed
    /// returns without walking at all. An assembly loaded after - or concurrently with - a walk is not
    /// in that set, so the next call walks again and picks it up.
    /// </para>
    /// <para>
    /// <c language="csharp">AddBindingsByConvention</c> and <c language="csharp">AddSelfBindings</c> call this for themselves. A host that
    /// builds a type universe <em>before</em> either of those - resolving <see cref="ITypes"/> from a
    /// container, or reading <see cref="Types.Instance"/> - has to call this first, or the universe is
    /// built from an incomplete provider set and silently misses everything the walk would have brought
    /// in. It does not announce itself: a shorter discovery result is indistinguishable from a feature
    /// nobody wrote.
    /// </para>
    /// </remarks>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Only reached when reference enumeration is supported. Referenced assemblies may have been removed by trimming or fail to load and are skipped; NativeAOT runs compiled module initializers at startup instead.")]
    public static void EnsureProvidersRegistered() =>
        EnsureProvidersRegistered(AssemblyReferenceEnumeration.IsSupported, static assembly => assembly.GetReferencedAssemblies());

    /// <summary>
    /// Gets the live providers in registration order with the revision of that snapshot.
    /// </summary>
    /// <param name="revision">Changes whenever a provider is added or collected.</param>
    /// <returns>The registered providers.</returns>
    internal static ICanProvideAssembliesForDiscovery[] GetProviderSnapshot(out long revision)
    {
        lock (_gate)
        {
            var providers = new List<ICanProvideAssembliesForDiscovery>(_providers.Count);
            foreach (var registration in _providers)
            {
                if (registration.Provider is { } provider)
                {
                    providers.Add(provider);
                }
            }

            if (providers.Count != _providers.Count)
            {
                _providers.RemoveAll(static registration => registration.Provider is null);
                _providerRevision++;
            }

            revision = _providerRevision;
            return [.. providers];
        }
    }

    /// <summary>
    /// Ensures providers are registered when the runtime supports walking references.
    /// </summary>
    /// <param name="referencesCanBeEnumerated">Whether the runtime supports reference enumeration.</param>
    /// <param name="referencesOf">The operation that enumerates an assembly's references.</param>
    internal static void EnsureProvidersRegistered(bool referencesCanBeEnumerated, Func<Assembly, AssemblyName[]> referencesOf)
    {
        if (!referencesCanBeEnumerated)
        {
            return;
        }

        // Walks can overlap: binding and module initialization may call back into discovery on another
        // thread. Let the runtime coordinate initialization and use the thread-safe weak table to
        // publish processed assemblies separately, without a lock around the walk.
        var loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();
        if (!Array.TrueForAll(loadedAssemblies, IsProcessed))
        {
            WalkAssemblyClosureAndRunModuleConstructors(loadedAssemblies, referencesOf);
        }
    }

    /// <summary>
    /// Walks the reference closure of every assembly no previous walk processed, loads what is missing and runs
    /// each newly reached module constructor.
    /// </summary>
    /// <param name="loadedAssemblies">The assemblies loaded at the start of the walk.</param>
    /// <param name="referencesOf">The operation that enumerates an assembly's references.</param>
    /// <remarks>
    /// The walk is incremental. An assembly a previous walk processed had its whole reference closure loaded
    /// and processed by that walk, so only what is new since then - an assembly loaded by the application, a
    /// late-loaded plugin, a dynamic or collectible assembly a library emitted - is walked from.
    /// </remarks>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Only reached when reference enumeration is supported. Referenced assemblies may have been removed by trimming or fail to load and are skipped; NativeAOT runs compiled module initializers at startup instead.")]
    static void WalkAssemblyClosureAndRunModuleConstructors(Assembly[] loadedAssemblies, Func<Assembly, AssemblyName[]> referencesOf)
    {
        var newlyReached = new List<Assembly>();
        var reached = new HashSet<Assembly>();
        var visitedReferences = new Dictionary<AssemblyLoadContext, HashSet<string>>(ReferenceEqualityComparer.Instance);
        var referencesToLoad = new Queue<(AssemblyLoadContext Context, AssemblyName Name)>();

        foreach (var loadedAssembly in loadedAssemblies)
        {
            Reach(loadedAssembly);
        }

        if (Assembly.GetEntryAssembly() is { } entryAssembly)
        {
            Reach(entryAssembly);
        }

        while (referencesToLoad.TryDequeue(out var reference))
        {
            if (TryLoad(reference.Context, reference.Name) is { } assembly)
            {
                Reach(assembly);
            }
        }

        RunModuleConstructorsAndMarkProcessed(newlyReached);

        void Reach(Assembly assembly)
        {
            // A processed assembly's closure was walked when it was processed; walking it again finds nothing.
            if (IsProcessed(assembly) || !reached.Add(assembly))
            {
                return;
            }

            newlyReached.Add(assembly);
            var context = AssemblyLoadContext.GetLoadContext(assembly) ?? AssemblyLoadContext.Default;
            if (!visitedReferences.TryGetValue(context, out var names))
            {
                names = [with(StringComparer.OrdinalIgnoreCase)];
                visitedReferences.Add(context, names);
            }

            foreach (var referencedAssemblyName in referencesOf(assembly))
            {
                if (names.Add(referencedAssemblyName.FullName))
                {
                    referencesToLoad.Enqueue((context, referencedAssemblyName));
                }
            }
        }
    }

    static Assembly? TryLoad(AssemblyLoadContext context, AssemblyName assemblyName)
    {
        try
        {
            return context.LoadFromAssemblyName(assemblyName);
        }
        catch (Exception exception) when (exception is FileNotFoundException or FileLoadException or BadImageFormatException)
        {
            return null;
        }
    }

    static void RunModuleConstructorsAndMarkProcessed(List<Assembly> assemblies)
    {
        foreach (var assembly in assemblies)
        {
            if (!assembly.IsDynamic)
            {
                RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);
            }

            // Dynamic assemblies are marked as processed too - they have no module constructor to run,
            // and leaving them out would trigger a walk on every call for as long as one is loaded.
            _assembliesProcessedByClosureWalk.AddOrUpdate(assembly, _processed);
        }
    }

    static bool IsProcessed(Assembly assembly) => _assembliesProcessedByClosureWalk.TryGetValue(assembly, out _);

    sealed class ProviderRegistration(ICanProvideAssembliesForDiscovery provider, bool collectible)
    {
        readonly WeakReference<ICanProvideAssembliesForDiscovery>? _weak = collectible ? new(provider) : null;

        public ICanProvideAssembliesForDiscovery? Provider => _weak?.TryGetTarget(out var provider) == true ? provider : StrongProvider;

        ICanProvideAssembliesForDiscovery? StrongProvider { get; } = collectible ? null : provider;
    }
}
