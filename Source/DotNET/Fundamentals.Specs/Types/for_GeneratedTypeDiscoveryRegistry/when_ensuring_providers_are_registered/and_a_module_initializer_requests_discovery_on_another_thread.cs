// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Cratis.Types.for_GeneratedTypeDiscoveryRegistry.when_ensuring_providers_are_registered;

public class and_a_module_initializer_requests_discovery_on_another_thread : Specification
{
    const string _childProcessMarker = "CRATIS_DISCOVERY_DURING_MODULE_INITIALIZATION";
    const string _probeAssemblyName = "Cratis.Fundamentals.Specs.ModuleInitializerProbe";
    const string _probeCallbackKey = "DiscoveryDuringModuleInitialization";

    bool _bothCallsCompleted;

    void Because()
    {
        if (Environment.GetEnvironmentVariable(_childProcessMarker) is not null)
        {
            WalkDuringModuleInitialization();
            _bothCallsCompleted = true;
            return;
        }

        // A walk waiting on an initializer cannot be interrupted. Isolate the two threads so a
        // failed test can end without keeping the registry locked for the rest of the suite.
        var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(typeof(and_a_module_initializer_requests_discovery_on_another_thread).Assembly.Location);
        startInfo.ArgumentList.Add("-class");
        startInfo.ArgumentList.Add(typeof(and_a_module_initializer_requests_discovery_on_another_thread).FullName!);
        startInfo.Environment[_childProcessMarker] = "1";

        using var child = Process.Start(startInfo)!;
        if (!child.WaitForExit(TimeSpan.FromSeconds(10)))
        {
            child.Kill();
            child.WaitForExit();
            return;
        }

        _bothCallsCompleted = child.ExitCode == 0;
    }

    [Fact] void should_complete_both_discovery_calls() => _bothCallsCompleted.ShouldBeTrue();

    static void WalkDuringModuleInitialization()
    {
        using var initializerEntered = new ManualResetEventSlim();
        using var walkReachedProbe = new ManualResetEventSlim();
        Action discoverFromInitializer = DiscoverFromInitializer;
        AppDomain.CurrentDomain.SetData(_probeCallbackKey, discoverFromInitializer);

        var probe = Assembly.Load(_probeAssemblyName);
        var initializer = Task.Factory.StartNew(
            () => RuntimeHelpers.RunModuleConstructor(probe.ManifestModule.ModuleHandle),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        initializerEntered.Wait();
        GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered(true, assembly =>
        {
            if (assembly == probe)
            {
                walkReachedProbe.Set();
            }

            return assembly.GetReferencedAssemblies();
        });
        initializer.GetAwaiter().GetResult();
        AppDomain.CurrentDomain.SetData(_probeCallbackKey, null);

        void DiscoverFromInitializer()
        {
            initializerEntered.Set();
            walkReachedProbe.Wait();
            GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered();
        }
    }
}
