// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;

namespace Cratis.Types.for_GeneratedTypeDiscoveryRegistry.when_ensuring_providers_are_registered;

public class and_a_reference_has_a_namesake_in_another_load_context : Specification
{
    const string _childProcessMarker = "CRATIS_DISCOVERY_NAMESAKE_LOAD_CONTEXTS";
    const string _probeAssemblyName = "Cratis.Fundamentals.Specs.ModuleInitializerProbe";
    const string _probeTypeName = $"{_probeAssemblyName}.ModuleInitializerProbeService";

    bool _bothContextsRegistered;

    void Because() => _bothContextsRegistered = Environment.GetEnvironmentVariable(_childProcessMarker) is not null
        ? DiscoverProvidersInBothContexts()
        : RunInChildProcess();

    [Fact] void should_register_the_dependency_from_each_requesting_context() => _bothContextsRegistered.ShouldBeTrue();

    static bool RunInChildProcess()
    {
        // Keep the namesake providers out of the registry used by the other specs.
        var specType = typeof(and_a_reference_has_a_namesake_in_another_load_context);
        var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(specType.Assembly.Location);
        startInfo.ArgumentList.Add("-class");
        startInfo.ArgumentList.Add(specType.FullName!);
        startInfo.Environment[_childProcessMarker] = "1";

        using var child = Process.Start(startInfo)!;
        if (!child.WaitForExit(TimeSpan.FromSeconds(20)))
        {
            child.Kill();
            child.WaitForExit();
            return false;
        }

        return child.ExitCode == 0;
    }

    static bool DiscoverProvidersInBothContexts()
    {
        var defaultProbe = Assembly.Load(_probeAssemblyName);
        var firstContext = new ProbeLoadContext(defaultProbe.Location);
        var secondContext = new ProbeLoadContext(defaultProbe.Location);

        // Both requesters name the same dependency in metadata but never use it at runtime.
        var builder = new PersistedAssemblyBuilder(new AssemblyName("DiscoveryRequester"), typeof(object).Assembly);
        var module = builder.DefineDynamicModule("DiscoveryRequester");
        var requester = module.DefineType("Requester");
        requester.DefineField("Dependency", defaultProbe.GetType(_probeTypeName, throwOnError: true)!, FieldAttributes.Private);
        requester.CreateType();

        using var image = new MemoryStream();
        builder.Save(image);
        image.Position = 0;
        firstContext.LoadFromStream(image);
        image.Position = 0;
        secondContext.LoadFromStream(image);

        GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered();
        var registeredProbeContexts = GeneratedTypeDiscoveryRegistry.Providers.Select(provider => provider.GetType().Assembly)
            .Where(assembly => assembly.GetName().Name == _probeAssemblyName)
            .Select(AssemblyLoadContext.GetLoadContext).ToHashSet();
        return registeredProbeContexts.Contains(firstContext) && registeredProbeContexts.Contains(secondContext);
    }

    sealed class ProbeLoadContext(string probePath) : AssemblyLoadContext(isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName) =>
            assemblyName.Name == _probeAssemblyName ? LoadFromAssemblyPath(probePath) : null;
    }
}
