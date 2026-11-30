// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Types.for_GeneratedTypeDiscoveryRegistry.when_ensuring_providers_are_registered;

[Collection(typeof(CollectibleProviderSpecs))]
public class and_a_collectible_plugin_registers_a_provider : Specification
{
    const string _probeAssemblyName = "Cratis.Fundamentals.Specs.ModuleInitializerProbe";
    const string _probeTypeName = $"{_probeAssemblyName}.ModuleInitializerProbeService";

    WeakReference _loadContext;
    bool _discoveredWhileLoaded;

    void Establish() => (_loadContext, _discoveredWhileLoaded) = DiscoverAndUnloadPlugin();

    void Because()
    {
        for (var collection = 0; collection < 50 && _loadContext.IsAlive; collection++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    [Fact] void should_discover_the_plugins_type_while_it_is_loaded() => _discoveredWhileLoaded.ShouldBeTrue();
    [Fact] void should_allow_the_plugins_load_context_to_be_collected() => _loadContext.IsAlive.ShouldBeFalse();

    [MethodImpl(MethodImplOptions.NoInlining)]
    static (WeakReference Context, bool Discovered) DiscoverAndUnloadPlugin()
    {
        var path = Assembly.Load(_probeAssemblyName).Location;
        var context = new AssemblyLoadContext(null, isCollectible: true);
        try
        {
            var assembly = context.LoadFromAssemblyPath(path);
            GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered();
            var registered = GeneratedTypeDiscoveryRegistry.Providers.Any(provider => provider.GetType().Assembly == assembly);
            var universe = TypesServiceCollectionExtensions.CurrentTypeUniverse();
            return (new WeakReference(context), registered && universe.All.Contains(assembly.GetType(_probeTypeName, throwOnError: true)));
        }
        finally
        {
            context.Unload();
        }
    }
}
