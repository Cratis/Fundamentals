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
    internal static IServiceCollection AddBindingsByConventionUsingReflectionFallback(IServiceCollection services, Action<ConventionBindingDecision>? observer)
    {
        var types = Types.Types.Instance;
        var nonIgnoredTypes = types.All.Where(type => !ShouldIgnoreConvention(type)).ToArray();
        var reportedAmbiguities = new HashSet<Type>();
        var conventionBasedTypes = types.All
            .Where(_ => HasUnambiguousConventionInterface(_, nonIgnoredTypes, reportedAmbiguities, observer));

        foreach (var conventionBasedType in conventionBasedTypes)
        {
            var interfaceToBind = types.All.First(_ => _.IsInterface && IsConventionInterface(_, conventionBasedType));
            var binding = new ConventionServiceBinding(interfaceToBind, conventionBasedType, GetServiceLifetime(conventionBasedType));
            RegisterReflectedConvention(services, binding, observer);
        }

        return services;
    }

    /// <summary>
    /// Adds self bindings using reflection; exposed for specifications.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/> to add to.</param>
    /// <returns><see cref="IServiceCollection"/> for continuation.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2067", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    internal static IServiceCollection AddSelfBindingsUsingReflectionFallback(IServiceCollection services)
    {
        var candidates = Types.Types.Instance.All
            .Where(_ => IsSelfBindingCandidate(_) && !services.Any(s => s.ServiceType == _))
            .ToList();

        candidates.ForEach(_ => RegisterWithLifetime(services, _, _, GetServiceLifetime(_)));

        return services;
    }

    static bool IsConventionInterface(Type @interface, Type implementation) =>
        @interface.Namespace == implementation.Namespace && @interface.Name == $"I{implementation.Name}";

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    static bool HasUnambiguousConventionInterface(
        Type type,
        Type[] nonIgnoredTypes,
        HashSet<Type> reportedAmbiguities,
        Action<ConventionBindingDecision>? observer)
    {
        if (ShouldIgnoreConvention(type))
        {
            return false;
        }

        var conventionInterface = type.GetInterfaces().SingleOrDefault(i => IsConventionInterface(i, type));
        if (conventionInterface is null)
        {
            return false;
        }

        var competitors = nonIgnoredTypes.Where(candidate => candidate.HasInterface(conventionInterface)).ToArray();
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

    static void RegisterReflectedConvention(IServiceCollection services, ConventionServiceBinding binding, Action<ConventionBindingDecision>? observer)
    {
        if (services.Any(_ => _.ServiceType == binding.ServiceType))
        {
            Report(observer, binding, ConventionBindingSource.Reflection, ConventionBindingReason.ExistingRegistration);
            return;
        }

        if (binding.ImplementationType.IsAbstract)
        {
            Report(observer, binding, ConventionBindingSource.Reflection, ConventionBindingReason.AbstractSkipped);
            return;
        }

        RegisterWithLifetime(services, binding.ServiceType, binding.ImplementationType, binding.Lifetime);
        Report(observer, binding, ConventionBindingSource.Reflection, ConventionBindingReason.Registered);
    }

    static IServiceCollection AddBindingsByConventionObserved(IServiceCollection services, Action<ConventionBindingDecision>? observer)
    {
        AddDiagnosticsInstrumentation(services);

        return TryAddGeneratedBindingsByConvention(services, observer)
            ? services
            : AddBindingsByConventionUsingReflectionFallback(services, observer);
    }

    static string Identity(Type type) => type.AssemblyQualifiedName ?? type.FullName ?? type.Name;

    static void Report(Action<ConventionBindingDecision>? observer, ConventionServiceBinding binding, ConventionBindingSource source, ConventionBindingReason reason) =>
        observer?.Invoke(new ConventionBindingDecision(Identity(binding.ServiceType), [Identity(binding.ImplementationType)], binding.Lifetime, source, reason));

    static void AddDiagnosticsInstrumentation(IServiceCollection services)
    {
        services.TryAddSingleton(typeof(IMeter<>), typeof(UnkeyedMeter<>));
        services.TryAddSingleton(typeof(IActivitySource<>), typeof(UnkeyedActivitySource<>));
    }

    [UnconditionalSuppressMessage("Trimming", "IL2067", Justification = "Generated providers use DynamicDependency on their module initializer to preserve public instance constructors of bound non-static, non-abstract classes and structs that have them; implicit struct constructors have no IL member and are excluded. Hand-written providers must preserve their implementation types' public constructors themselves, for example with a matching DynamicDependency on kept code.")]
    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "Generated providers use DynamicDependency on their module initializer to preserve public instance constructors of bound non-static, non-abstract classes and structs that have them; implicit struct constructors have no IL member and are excluded. Hand-written providers must preserve their implementation types' public constructors themselves, for example with a matching DynamicDependency on kept code.")]
    static void RegisterWithLifetime(IServiceCollection services, Type serviceType, Type implementationType, ServiceLifetime lifetime)
    {
        _ = lifetime switch
        {
            ServiceLifetime.Singleton => services.AddSingleton(serviceType, implementationType),
            ServiceLifetime.Scoped => services.AddScoped(serviceType, implementationType),
            _ => services.AddTransient(serviceType, implementationType)
        };
    }

    static bool TryAddGeneratedBindingsByConvention(IServiceCollection services, Action<ConventionBindingDecision>? observer) =>
        TryAddGenerated(
            services,
            _ => _.ConventionServiceBindings,
            (binding, registeredServiceTypes) =>
            {
                if (registeredServiceTypes.Contains(binding.ServiceType))
                {
                    Report(observer, binding, ConventionBindingSource.Generated, ConventionBindingReason.ExistingRegistration);
                    return;
                }

                if (binding.ImplementationType.IsAbstract)
                {
                    Report(observer, binding, ConventionBindingSource.Generated, ConventionBindingReason.AbstractSkipped);
                    return;
                }

                RegisterWithLifetime(services, binding.ServiceType, binding.ImplementationType, binding.Lifetime);
                registeredServiceTypes.Add(binding.ServiceType);
                Report(observer, binding, ConventionBindingSource.Generated, ConventionBindingReason.Registered);
            });

    static bool TryAddGeneratedSelfBindings(IServiceCollection services) =>
        TryAddGenerated(
            services,
            _ => _.SelfBindings,
            (binding, registeredServiceTypes) =>
            {
                if (registeredServiceTypes.Contains(binding.ImplementationType))
                {
                    return;
                }

                RegisterWithLifetime(services, binding.ImplementationType, binding.ImplementationType, binding.Lifetime);
                registeredServiceTypes.Add(binding.ImplementationType);
            });

    static bool TryAddGenerated<TBinding>(
        IServiceCollection services,
        Func<ICanProvideConventionsForDependencyInjection, IEnumerable<TBinding>> selectBindings,
        Action<TBinding, HashSet<Type>> register)
    {
        GeneratedTypeDiscoveryRegistry.EnsureProvidersRegistered();

        var generatedBindings = GeneratedTypeDiscoveryRegistry.Providers
            .OfType<ICanProvideConventionsForDependencyInjection>()
            .SelectMany(selectBindings)
            .ToArray();

        if (generatedBindings.Length == 0)
        {
            return false;
        }

        var registeredServiceTypes = new HashSet<Type>(services.Select(_ => _.ServiceType));
        foreach (var binding in generatedBindings)
        {
            register(binding, registeredServiceTypes);
        }

        return true;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection-based convention scanning is a compatibility fallback when generated metadata is unavailable.")]
    static bool IsSelfBindingCandidate(Type type)
    {
        const TypeAttributes staticType = TypeAttributes.Abstract | TypeAttributes.Sealed;

        return !type.Attributes.HasFlag(staticType) &&
            !type.IsInterface &&
            !type.IsAbstract &&
            !ShouldIgnoreConvention(type) &&
            !ShouldIgnoreNamespace(type.Namespace ?? string.Empty) &&
            !HasConstructorWithUnresolvableParameters(type) &&
            !HasConstructorWithRecordTypes(type) &&
            !type.IsAssignableTo(typeof(Exception));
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
