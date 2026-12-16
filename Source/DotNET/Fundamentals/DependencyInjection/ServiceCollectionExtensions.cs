// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Cratis.Metrics;
using Cratis.Reflection;
using Cratis.Traces;
using Cratis.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Cratis.DependencyInjection;

/// <summary>
/// Extension methods for <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    static readonly string[] _namespacesToIgnoreForSelfBinding = ["System", "Microsoft"];

    /// <summary>
    /// Add service bindings by convention.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/> to add to.</param>
    /// <returns><see cref="IServiceCollection"/> for continuation.</returns>
    public static IServiceCollection AddBindingsByConvention(this IServiceCollection services) =>
        AddBindingsByConventionObserved(services, null);

    /// <summary>
    /// Add service bindings by convention, reporting each decision reached to a callback.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/> to add to.</param>
    /// <param name="report">Callback invoked synchronously for each decision. It must not mutate registration state; exceptions propagate without rollback.</param>
    /// <returns><see cref="IServiceCollection"/> for continuation.</returns>
    /// <remarks>
    /// Reporting is observational and incomplete by design: see <see cref="ConventionBindingDecision"/>.
    /// </remarks>
    public static IServiceCollection AddBindingsByConvention(this IServiceCollection services, Action<ConventionBindingDecision> report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return AddBindingsByConventionObserved(services, report);
    }

    /// <summary>
    /// Add self bindings for types that are not already registered.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/> to add to.</param>
    /// <returns><see cref="IServiceCollection"/> for continuation.</returns>
    public static IServiceCollection AddSelfBindings(this IServiceCollection services)
    {
        AddDiagnosticsInstrumentation(services);

        return TryAddGeneratedSelfBindings(services)
            ? services
            : AddSelfBindingsUsingReflectionFallback(services);
    }

    /// <summary>
    /// Adds convention bindings using reflection; exposed for specifications.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/> to add to.</param>
    /// <param name="observer">Optional decision observer.</param>
    /// <returns><see cref="IServiceCollection"/> for continuation.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    internal static IServiceCollection AddBindingsByConventionUsingReflectionFallback(IServiceCollection services, Action<ConventionBindingDecision>? observer)
    {
        var types = Types.Types.Instance;
        var nonIgnoredTypes = types.All.Where(type => !ShouldIgnoreConvention(type)).ToArray();

        static bool convention(Type i, Type t) => i.Namespace == t.Namespace && i.Name == $"I{t.Name}";

        var reportedAmbiguities = new HashSet<Type>();
        var conventionBasedTypes = types.All
            .Where(_ =>
            {
                if (ShouldIgnoreConvention(_))
                {
                    return false;
                }

                var interfaces = _.GetInterfaces();
                if (interfaces.Length > 0)
                {
                    var conventionInterface = interfaces.SingleOrDefault(i => convention(i, _));
                    if (conventionInterface != default)
                    {
                        var competitors = nonIgnoredTypes.Where(type => type.HasInterface(conventionInterface)).ToArray();
                        if (competitors.Length == 1)
                        {
                            return true;
                        }

                        if (observer is not null && reportedAmbiguities.Add(conventionInterface))
                        {
                            observer(new ConventionBindingDecision(
                                Identity(conventionInterface),
                                [.. competitors.Select(Identity)],
                                null,
                                ConventionBindingSource.Reflection,
                                ConventionBindingReason.Ambiguous));
                        }

                        return false;
                    }
                }
                return false;
            });

        foreach (var conventionBasedType in conventionBasedTypes)
        {
            var interfaceToBind = types.All.First(_ => _.IsInterface && convention(_, conventionBasedType));
            var lifetime = GetServiceLifetime(conventionBasedType);
            if (services.Any(_ => _.ServiceType == interfaceToBind))
            {
                Report(observer, interfaceToBind, conventionBasedType, lifetime, ConventionBindingSource.Reflection, ConventionBindingReason.ExistingRegistration);
                continue;
            }

            if (conventionBasedType.IsAbstract)
            {
                Report(observer, interfaceToBind, conventionBasedType, lifetime, ConventionBindingSource.Reflection, ConventionBindingReason.AbstractSkipped);
                continue;
            }

            _ = lifetime switch
            {
                ServiceLifetime.Singleton => services.AddSingleton(interfaceToBind, conventionBasedType),
                ServiceLifetime.Scoped => services.AddScoped(interfaceToBind, conventionBasedType),
                _ => services.AddTransient(interfaceToBind, conventionBasedType)
            };
            Report(observer, interfaceToBind, conventionBasedType, lifetime, ConventionBindingSource.Reflection, ConventionBindingReason.Registered);
        }

        return services;
    }

    static IServiceCollection AddBindingsByConventionObserved(IServiceCollection services, Action<ConventionBindingDecision>? observer)
    {
        AddDiagnosticsInstrumentation(services);

        return TryAddGeneratedBindingsByConvention(services, observer)
            ? services
            : AddBindingsByConventionUsingReflectionFallback(services, observer);
    }

    static string Identity(Type type) => type.AssemblyQualifiedName ?? type.FullName ?? type.Name;

    static void Report(Action<ConventionBindingDecision>? observer, ConventionServiceBinding binding, ConventionBindingReason reason) =>
        Report(observer, binding.ServiceType, binding.ImplementationType, binding.Lifetime, ConventionBindingSource.Generated, reason);

    static void Report(
        Action<ConventionBindingDecision>? observer,
        Type service,
        Type implementation,
        ServiceLifetime lifetime,
        ConventionBindingSource source,
        ConventionBindingReason reason) =>
        observer?.Invoke(new ConventionBindingDecision(Identity(service), [Identity(implementation)], lifetime, source, reason));

    static void AddDiagnosticsInstrumentation(IServiceCollection services)
    {
        services.TryAddSingleton(typeof(IMeter<>), typeof(UnkeyedMeter<>));
        services.TryAddSingleton(typeof(IActivitySource<>), typeof(UnkeyedActivitySource<>));
    }

    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "Generated providers use DynamicDependency on their module initializer to preserve public instance constructors of bound non-static, non-abstract classes and structs that have them; implicit struct constructors have no IL member and are excluded. Hand-written providers must preserve their implementation types' public constructors themselves, for example with a matching DynamicDependency on kept code.")]
    static bool TryAddGeneratedBindingsByConvention(IServiceCollection services, Action<ConventionBindingDecision>? observer)
    {
        GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered();

        var generatedBindings = GeneratedTypeDiscoveryRegistry.Providers
            .OfType<ICanProvideConventionsForDependencyInjection>()
            .SelectMany(_ => _.ConventionServiceBindings)
            .ToArray();

        if (generatedBindings.Length == 0)
        {
            return false;
        }

        var registeredServiceTypes = new HashSet<Type>(services.Select(_ => _.ServiceType));
        foreach (var binding in generatedBindings)
        {
            if (registeredServiceTypes.Contains(binding.ServiceType))
            {
                Report(observer, binding, ConventionBindingReason.ExistingRegistration);
                continue;
            }

            if (binding.ImplementationType.IsAbstract)
            {
                Report(observer, binding, ConventionBindingReason.AbstractSkipped);
                continue;
            }

            _ = binding.Lifetime switch
            {
                ServiceLifetime.Singleton => services.AddSingleton(binding.ServiceType, binding.ImplementationType),
                ServiceLifetime.Scoped => services.AddScoped(binding.ServiceType, binding.ImplementationType),
                _ => services.AddTransient(binding.ServiceType, binding.ImplementationType)
            };
            registeredServiceTypes.Add(binding.ServiceType);
            Report(observer, binding, ConventionBindingReason.Registered);
        }

        return true;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "Generated providers use DynamicDependency on their module initializer to preserve public instance constructors of bound non-static, non-abstract classes and structs that have them; implicit struct constructors have no IL member and are excluded. Hand-written providers must preserve their implementation types' public constructors themselves, for example with a matching DynamicDependency on kept code.")]
    static bool TryAddGeneratedSelfBindings(IServiceCollection services)
    {
        GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered();

        var generatedBindings = GeneratedTypeDiscoveryRegistry.Providers
            .OfType<ICanProvideConventionsForDependencyInjection>()
            .SelectMany(_ => _.SelfBindings)
            .ToArray();

        if (generatedBindings.Length == 0)
        {
            return false;
        }

        var registeredServiceTypes = new HashSet<Type>(services.Select(_ => _.ServiceType));
        foreach (var binding in generatedBindings)
        {
            if (registeredServiceTypes.Contains(binding.ImplementationType))
            {
                continue;
            }

            _ = binding.Lifetime switch
            {
                ServiceLifetime.Singleton => services.AddSingleton(binding.ImplementationType, binding.ImplementationType),
                ServiceLifetime.Scoped => services.AddScoped(binding.ImplementationType, binding.ImplementationType),
                _ => services.AddTransient(binding.ImplementationType, binding.ImplementationType)
            };
            registeredServiceTypes.Add(binding.ImplementationType);
        }

        return true;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2067", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    static IServiceCollection AddSelfBindingsUsingReflectionFallback(IServiceCollection services)
    {
        const TypeAttributes staticType = TypeAttributes.Abstract | TypeAttributes.Sealed;

        Types.Types.Instance.All.Where(_ =>
            !_.Attributes.HasFlag(staticType) &&
            !_.IsInterface &&
            !_.IsAbstract &&
            !ShouldIgnoreConvention(_) &&
            !ShouldIgnoreNamespace(_.Namespace ?? string.Empty) &&
            !HasConstructorWithUnresolvableParameters(_) &&
            !HasConstructorWithRecordTypes(_) &&
            !_.IsAssignableTo(typeof(Exception)) &&
            !services.Any(s => s.ServiceType == _)).ToList().ForEach(_ =>
        {
#pragma warning disable SA1312 // Variable names should begin with lower-case letter
            var __ = GetServiceLifetime(_) switch
            {
                ServiceLifetime.Singleton => services.AddSingleton(_, _),
                ServiceLifetime.Scoped => services.AddScoped(_, _),
                _ => services.AddTransient(_, _)
            };
#pragma warning restore SA1312 // Variable names should begin with lower-case letter
        });

        return services;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    static bool ShouldIgnoreConvention(Type type) =>
        type.HasAttribute<IgnoreConventionAttribute>();

    static bool ShouldIgnoreNamespace(string namespaceToCheck) =>
        _namespacesToIgnoreForSelfBinding.Any(namespaceToCheck.StartsWith);

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    static bool HasConstructorWithUnresolvableParameters(Type type) =>
        type.GetConstructors().Any(_ => _.GetParameters().Any(p => p.ParameterType.IsAPrimitiveType()));

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    static bool HasConstructorWithRecordTypes(Type type) =>
        type.GetConstructors().Any(_ => _.GetParameters().Any(p => p.ParameterType.IsRecord()));

    static ServiceLifetime GetServiceLifetime(Type type)
    {
        if (type.HasAttribute<SingletonAttribute>())
        {
            return ServiceLifetime.Singleton;
        }

        if (type.HasAttribute<ScopedAttribute>())
        {
            return ServiceLifetime.Scoped;
        }

        return ServiceLifetime.Transient;
    }
}
