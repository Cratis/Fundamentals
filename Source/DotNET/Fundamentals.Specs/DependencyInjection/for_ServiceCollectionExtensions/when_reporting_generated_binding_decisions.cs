// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.DependencyInjection.for_ServiceCollectionExtensions;

public class when_reporting_generated_binding_decisions : Specification
{
    List<ConventionBindingDecision> _decisions;
    IServiceCollection _withCallback;
    IServiceCollection _withoutCallback;

    void Establish()
    {
        _decisions = [];
        _withCallback = new ServiceCollection();
        _withCallback.AddSingleton<IObservedExisting, ObservedExisting>();
        _withoutCallback = new ServiceCollection();
        _withoutCallback.AddSingleton<IObservedExisting, ObservedExisting>();
        GeneratedTypeDiscoveryRegistry.Register(new observed_convention_provider());
    }

    void Because()
    {
        _withCallback.AddBindingsByConvention(_decisions.Add);
        _withoutCallback.AddBindingsByConvention();
    }

    ConventionBindingDecision For<T>() => _decisions.First(_ => _.Service == typeof(T).AssemblyQualifiedName);

    [Fact] void should_report_registered_with_attempted_lifetime() => (For<IObservedRegistered>().Reason, For<IObservedRegistered>().Lifetime, For<IObservedRegistered>().Source)
        .ShouldEqual((ConventionBindingReason.Registered, ServiceLifetime.Scoped, ConventionBindingSource.Generated));
    [Fact] void should_report_existing_registration() => For<IObservedExisting>().Reason.ShouldEqual(ConventionBindingReason.ExistingRegistration);
    [Fact] void should_report_abstract_skipped() => For<IObservedAbstract>().Reason.ShouldEqual(ConventionBindingReason.AbstractSkipped);
    [Fact] void should_register_the_same_descriptors_with_and_without_callback() =>
        _withCallback.Where(_ => _.ServiceType.Name.StartsWith("IObserved")).Select(_ => (_.ServiceType, _.ImplementationType, _.Lifetime))
            .SequenceEqual(_withoutCallback.Where(_ => _.ServiceType.Name.StartsWith("IObserved")).Select(_ => (_.ServiceType, _.ImplementationType, _.Lifetime))).ShouldBeTrue();
}

public interface IObservedRegistered;

public class ObservedRegisteredService : IObservedRegistered;

public interface IObservedExisting;

public class ObservedExisting : IObservedExisting;

public interface IObservedAbstract;

public abstract class ObservedAbstract : IObservedAbstract;

class observed_convention_provider : ICanProvideAssembliesForDiscovery, ICanProvideContractToImplementorsForDiscovery, ICanProvideConventionsForDependencyInjection
{
    public IEnumerable<Assembly> Assemblies => [typeof(observed_convention_provider).Assembly];

    public IEnumerable<Type> DefinedTypes => [];

    public IEnumerable<ConventionServiceBinding> ConventionServiceBindings =>
    [
        new(typeof(IObservedRegistered), typeof(ObservedRegisteredService), ServiceLifetime.Scoped),
        new(typeof(IObservedExisting), typeof(ObservedExisting), ServiceLifetime.Transient),
        new(typeof(IObservedAbstract), typeof(ObservedAbstract), ServiceLifetime.Transient)
    ];

    public IEnumerable<ConventionSelfBinding> SelfBindings => [];

    public IDictionary<Type, IEnumerable<Type>> ContractsAndImplementors => new Dictionary<Type, IEnumerable<Type>>();

    public void Initialize()
    {
    }
}
