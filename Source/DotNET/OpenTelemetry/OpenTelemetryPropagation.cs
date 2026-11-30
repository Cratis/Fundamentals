// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;

namespace Cratis.OpenTelemetry;

/// <summary>
/// Represents helpers for configuring context propagation.
/// </summary>
static class OpenTelemetryPropagation
{
    /// <summary>
    /// Sets the default text map propagator from a comma-separated list of propagator names.
    /// </summary>
    /// <param name="configured">The configured names; preserves the current propagator when null. "none" disables propagation.</param>
    internal static void Configure(string? configured)
    {
        if (configured is null)
        {
            return;
        }

        var names = Names(configured);
        var propagators = names.Contains("none", StringComparer.OrdinalIgnoreCase) ? [] : names.Select(Create).OfType<TextMapPropagator>().ToArray();
        Sdk.SetDefaultTextMapPropagator(new CompositeTextMapPropagator(propagators));
    }

    /// <summary>
    /// Determines whether the configured names disable propagation.
    /// </summary>
    /// <param name="configured">The configured names.</param>
    /// <returns>Whether the list includes the name none.</returns>
    internal static bool IsDisabled(string? configured) => configured is not null && Names(configured).Contains("none", StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Configures the framework propagator without replacing an application registration.
    /// </summary>
    /// <param name="services">The host service registrations.</param>
    /// <param name="isDisabled">Resolves the host's propagation policy.</param>
    internal static void ConfigureHost(IServiceCollection services, Func<IServiceProvider, bool> isDisabled)
    {
        var serviceType = typeof(DistributedContextPropagator);
        var registrations = services.Where(service => service.ServiceType == serviceType && !service.IsKeyedService).ToArray();
        if (registrations.Length == 0)
        {
            services.AddSingleton<DistributedContextPropagator>(provider => isDisabled(provider)
                ? new DisabledDistributedContextPropagator()
                : DistributedContextPropagator.Current);
            return;
        }

        // ASP.NET Core registers the default as a singleton instance. Leave other instances,
        // factories, and application registrations added alongside the framework default intact.
        var frameworkDefault = DistributedContextPropagator.CreateDefaultPropagator();
        if (registrations.Length == 1 && ReferenceEquals(registrations[0].ImplementationInstance, frameworkDefault))
        {
            services[services.IndexOf(registrations[0])] = ServiceDescriptor.Singleton<DistributedContextPropagator>(provider => isDisabled(provider)
                ? new DisabledDistributedContextPropagator()
                : frameworkDefault);
        }
    }

    static IEnumerable<string> Names(string configured) => configured.Split(',').Select(name => name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase);

    static TextMapPropagator? Create(string name) => name.ToLowerInvariant() switch
    {
        "tracecontext" => new TraceContextPropagator(),
        "baggage" => new BaggagePropagator(),
        _ => null
    };
}
