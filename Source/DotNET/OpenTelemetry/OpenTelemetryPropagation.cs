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

        var propagators = EnabledNames(configured).Select(Create).OfType<TextMapPropagator>().ToArray();
        Sdk.SetDefaultTextMapPropagator(new CompositeTextMapPropagator(propagators));
    }

    /// <summary>
    /// Configures the framework propagator without replacing an application registration.
    /// </summary>
    /// <param name="services">The host service registrations.</param>
    /// <param name="readConfiguration">Reads the configured names when the host resolves its propagator.</param>
    internal static void ConfigureHost(IServiceCollection services, Func<IServiceProvider, string?> readConfiguration)
    {
        var serviceType = typeof(DistributedContextPropagator);
        var registrations = services.Where(service => service.ServiceType == serviceType && !service.IsKeyedService).ToArray();
        if (registrations.Length == 0)
        {
            services.AddSingleton(provider => ForIngress(readConfiguration(provider), DistributedContextPropagator.Current));
            return;
        }

        // ASP.NET Core registers the default as a singleton instance. Leave other instances,
        // factories, and application registrations added alongside the framework default intact.
        var frameworkDefault = DistributedContextPropagator.CreateDefaultPropagator();
        if (registrations.Length == 1 && ReferenceEquals(registrations[0].ImplementationInstance, frameworkDefault))
        {
            services[services.IndexOf(registrations[0])] = ServiceDescriptor.Singleton(provider => ForIngress(readConfiguration(provider), frameworkDefault));
        }
    }

    static DistributedContextPropagator ForIngress(string? configured, DistributedContextPropagator fallback)
    {
        if (configured is null)
        {
            return fallback;
        }

        var names = EnabledNames(configured);
        var traceContext = names.Contains("tracecontext", StringComparer.OrdinalIgnoreCase);
        var baggage = names.Contains("baggage", StringComparer.OrdinalIgnoreCase);
        var inject = !IsTurnedOff(configured);
        return traceContext && baggage ? fallback : new IngressContextPropagator(fallback, traceContext, baggage, inject);
    }

    static bool IsTurnedOff(string configured) => configured.Split(',', StringSplitOptions.TrimEntries).Contains("none", StringComparer.OrdinalIgnoreCase);

    static string[] EnabledNames(string configured)
    {
        return IsTurnedOff(configured) ? [] : [.. configured.Split(',', StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    static TextMapPropagator? Create(string name) => name.ToLowerInvariant() switch
    {
        "tracecontext" => new TraceContextPropagator(),
        "baggage" => new BaggagePropagator(),
        _ => null
    };
}
