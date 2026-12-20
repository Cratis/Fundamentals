// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reflection;
using Cratis.Collections;
using Cratis.DependencyInjection;

namespace Cratis.Types;

/// <summary>
/// Represents an implementation of <see cref="ITypes"/>.
/// </summary>
public class Types : ITypes
{
    /// <summary>
    /// Gets the global instance of <see cref="Types"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Its recommended to use the singleton defined here, rather than building your own instance.
    /// This is due to the performance impact of scanning all assemblies in the application.
    /// </para>
    /// <para>
    /// Know what it is a snapshot of before relying on it. Being a static field, it is built the first
    /// time anything touches this type and reads <see cref="GeneratedTypeDiscoveryRegistry"/> exactly
    /// once, at that moment. Collectible providers are excluded so this process-wide snapshot does not
    /// keep plugins loaded. Providers registered later never reach it - and they do arrive later:
    /// <c language="csharp">AddBindingsByConvention</c> and <c language="csharp">AddSelfBindings</c> walk the assembly reference closure and
    /// run module constructors, registering providers for assemblies nothing had touched yet. Touch this
    /// before that walk and the universe is missing everything the walk would have brought in, silently,
    /// because a shorter <see cref="FindMultiple{T}"/> result is indistinguishable from a feature nobody
    /// wrote.
    /// </para>
    /// <para>
    /// A composition root that wants the universe as it stands should let
    /// <c language="csharp">AddTypeDiscovery()</c> supply it - that reuses one universe per distinct provider set and
    /// rebuilds when the set grows - rather than capturing this field early and holding it. Outside a
    /// container, <c language="csharp">TypesServiceCollectionExtensions.CurrentTypeUniverse()</c> returns that same
    /// instance, and <see cref="GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered()"/> is what
    /// makes the provider set complete before either is read.
    /// </para>
    /// </remarks>
    public static readonly Types Instance = CreateDefault(
        [.. GeneratedTypeDiscoveryRegistry.Providers.Where(static provider => !provider.GetType().Assembly.IsCollectible)]);

    readonly ContractToImplementorsMap _contractToImplementorsMap = new();
    readonly List<Assembly> _assemblies = [];

    /// <summary>
    /// Initializes a new instance of <see cref="Types"/>.
    /// </summary>
    /// <remarks>
    /// This will automatically set up <see cref="Types"/> using generated providers when available,
    /// and otherwise use the <see cref="ProjectReferencedAssemblies"/> and <see cref="PackageReferencedAssemblies"/> providers.
    /// <see cref="DiscoveryMode"/> reports which of the two it chose.
    /// </remarks>
    public Types()
        : this(SelectDefaultProviders(GeneratedTypeDiscoveryRegistry.GetProviderSnapshot(out _), out var discoveryMode), discoveryMode)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="Types"/>.
    /// </summary>
    /// <param name="assemblyProviders">Collection of assembly providers.</param>
    public Types(IEnumerable<ICanProvideAssembliesForDiscovery> assemblyProviders)
        : this(assemblyProviders, TypeDiscoveryMode.Explicit)
    {
    }

    Types(IEnumerable<ICanProvideAssembliesForDiscovery> assemblyProviders, TypeDiscoveryMode discoveryMode)
    {
        DiscoveryMode = discoveryMode;
        var providers = assemblyProviders.ToArray();

        providers.ForEach(_ => _.Initialize());
        var assemblies = providers.SelectMany(_ => _.Assemblies).Distinct();
        _assemblies.AddRange(assemblies);

        // Materialized once - the universe is immutable after construction, and All is iterated by every
        // convention-based lookup, so a lazy Distinct() would re-enumerate and re-hash the full set each time.
        All = [.. providers.SelectMany(static p => SafelyEnumerate(() => p.DefinedTypes)).Distinct()];

        // Reported here rather than at the end of the constructor because this is where the assembly set
        // is final - what follows only builds the contract map from it, and takes an early exit doing so.
        ReportUniverse();

        var precomputedProviders = providers.OfType<ICanProvideContractToImplementorsForDiscovery>().ToArray();
        if (precomputedProviders.Length > 0)
        {
            _contractToImplementorsMap.Feed(MergePrecomputedContracts(precomputedProviders));

            // For any providers that don't have precomputed mappings (e.g. a plain assembly provider
            // passed explicitly alongside generated providers), scan their types by reflection so that
            // their implementations are still discoverable.
            var nonPrecomputedTypes = providers
                .Where(static p => p is not ICanProvideContractToImplementorsForDiscovery)
                .SelectMany(static p => SafelyEnumerate(() => p.DefinedTypes))
                .Distinct();
            _contractToImplementorsMap.Feed(nonPrecomputedTypes);

            // Also map contracts for DI-registered types not captured in the precomputed map.
            // Types from referenced Cratis.* assemblies (e.g. Arc's QueryPerformerProvider
            // implementing IQueryPerformerProvider) are registered as self-bindings or service-binding
            // implementations but lack contract mappings because the precomputed map only covers the
            // local assembly. Feeding them here uses targeted reflection so IInstancesOf<T> can
            // discover them without falling back to a full assembly scan.
            var diRegisteredImplementations = providers
                .OfType<ICanProvideConventionsForDependencyInjection>()
                .SelectMany(static p => SafelyEnumerate(() => p.SelfBindings.Select(static b => b.ImplementationType)
                    .Concat(p.ConventionServiceBindings.Select(static b => b.ImplementationType))))
                .Distinct();
            _contractToImplementorsMap.Feed(diRegisteredImplementations);

            _contractToImplementorsMap.FeedTypes(All);
            return;
        }

        _contractToImplementorsMap.Feed(All);
    }

    /// <inheritdoc/>
    public TypeDiscoveryMode DiscoveryMode { get; }

    /// <inheritdoc/>
    public IEnumerable<Assembly> Assemblies => _assemblies;

    /// <inheritdoc/>
    public IEnumerable<Type> All { get; }

    /// <inheritdoc/>
    public Type FindSingle<T>() => FindSingle(typeof(T));

    /// <inheritdoc/>
    public IEnumerable<Type> FindMultiple<T>() => FindMultiple(typeof(T));

    /// <inheritdoc/>
    public Type FindSingle(Type type)
    {
        var typesFound = _contractToImplementorsMap.GetImplementorsFor(type);
        ThrowIfMultipleTypesFound(type, typesFound);
        return typesFound.SingleOrDefault()!;
    }

    /// <inheritdoc/>
    public IEnumerable<Type> FindMultiple(Type type)
        => _contractToImplementorsMap.GetImplementorsFor(type);

    /// <inheritdoc/>
    public Type FindTypeByFullName(string fullName)
    {
        var typeFound = _contractToImplementorsMap.All.SingleOrDefault(t => t.FullName == fullName);
        ThrowIfTypeNotFound(fullName, typeFound!);
        return typeFound!;
    }

    /// <summary>
    /// Builds a default type universe from the given snapshot of generated providers.
    /// </summary>
    /// <param name="generatedProviders">The registered generated providers.</param>
    /// <returns>The type universe.</returns>
    internal static Types CreateDefault(ICanProvideAssembliesForDiscovery[] generatedProviders) =>
        new(SelectDefaultProviders(generatedProviders, out var discoveryMode), discoveryMode);

    static Dictionary<Type, IEnumerable<Type>> MergePrecomputedContracts(IEnumerable<ICanProvideContractToImplementorsForDiscovery> precomputedProviders)
    {
        var contractsAndImplementors = new Dictionary<Type, HashSet<Type>>();

        foreach (var (contract, implementors) in precomputedProviders.SelectMany(_ => _.ContractsAndImplementors))
        {
            if (!contractsAndImplementors.TryGetValue(contract, out var currentImplementors))
            {
                currentImplementors = [];
                contractsAndImplementors[contract] = currentImplementors;
            }

            foreach (var implementor in implementors)
            {
                currentImplementors.Add(implementor);
            }
        }

        return contractsAndImplementors.ToDictionary(_ => _.Key, _ => _.Value.AsEnumerable());
    }

    static ICanProvideAssembliesForDiscovery[] SelectDefaultProviders(ICanProvideAssembliesForDiscovery[] generatedProviders, out TypeDiscoveryMode discoveryMode)
    {
        if (generatedProviders.Length > 0)
        {
            discoveryMode = TypeDiscoveryMode.Generated;
            return generatedProviders;
        }

        discoveryMode = TypeDiscoveryMode.Reflected;
        return
        [
            ProjectReferencedAssemblies.Instance,
            PackageReferencedAssemblies.Instance
        ];
    }

    /// <summary>
    /// Enumerates a provider-supplied sequence, tolerating a type that cannot be loaded — for example when a
    /// referenced assembly resolves to a version that no longer contains a referenced type. Elements collected
    /// before the failure are kept so type discovery continues instead of crashing application startup.
    /// </summary>
    /// <typeparam name="T">Type of element in the sequence.</typeparam>
    /// <param name="factory">Factory producing the sequence to enumerate.</param>
    /// <returns>The elements that could be enumerated successfully.</returns>
    static IEnumerable<T> SafelyEnumerate<T>(Func<IEnumerable<T>> factory)
    {
        IEnumerator<T>? enumerator = null;
        try
        {
            enumerator = factory().GetEnumerator();
        }
        catch (TypeLoadException)
        {
        }

        if (enumerator is null)
        {
            yield break;
        }

        using (enumerator)
        {
            while (true)
            {
                T current;
                try
                {
                    if (!enumerator.MoveNext())
                    {
                        break;
                    }

                    current = enumerator.Current;
                }
                catch (TypeLoadException)
                {
                    break;
                }

                yield return current;
            }
        }
    }

    /// <summary>
    /// Reports what the universe was built from, and warns when it reached nothing beyond this package.
    /// </summary>
    /// <remarks>
    /// A universe holding only <c language="csharp">Cratis.Fundamentals</c> is never legitimate for an application - every
    /// convention-based lookup will come back empty, and a shorter result is indistinguishable from a
    /// feature nobody wrote. One comparison catches it, where comparing against the reference closure
    /// would mean running the scan the generator exists to avoid.
    /// </remarks>
    void ReportUniverse()
    {
        var mode = DiscoveryMode.ToString();
        var assemblies = string.Join(", ", _assemblies.Select(_ => _.GetName().Name));
        TypeDiscoveryEventSource.Log.UniverseBuilt(mode, assemblies);

        if (_assemblies.Count == 1 && _assemblies[0] == typeof(Types).Assembly)
        {
            TypeDiscoveryEventSource.Log.UniverseContainsOnlyThisPackage(mode, assemblies);
        }
    }

    void ThrowIfMultipleTypesFound(Type type, IEnumerable<Type> typesFound)
    {
        if (typesFound.Count() > 1)
        {
            throw new MultipleTypesFound(type, typesFound);
        }
    }

    void ThrowIfTypeNotFound(string fullName, Type typeFound)
    {
        if (typeFound == null)
        {
            throw new UnableToResolveTypeByName(fullName);
        }
    }
}
