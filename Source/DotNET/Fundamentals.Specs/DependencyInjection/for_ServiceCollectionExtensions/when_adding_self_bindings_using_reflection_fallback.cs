// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;

namespace Cratis.DependencyInjection.for_ServiceCollectionExtensions;

public class when_adding_self_bindings_using_reflection_fallback : Specification
{
    IServiceCollection _services;

    void Establish()
    {
        _services = new ServiceCollection();
        _services.AddSingleton<FallbackAlreadyRegistered>(_ => new FallbackAlreadyRegistered());
    }

    void Because() => ServiceCollectionExtensions.AddSelfBindingsUsingReflectionFallback(_services);

    ServiceDescriptor[] DescriptorsFor<T>() => [.. _services.Where(_ => _.ServiceType == typeof(T))];

    [Fact] void should_register_plain_type_as_transient() => DescriptorsFor<FallbackPlain>().Single().Lifetime.ShouldEqual(ServiceLifetime.Transient);
    [Fact] void should_register_singleton_attributed_type_as_singleton() => DescriptorsFor<FallbackSingleton>().Single().Lifetime.ShouldEqual(ServiceLifetime.Singleton);
    [Fact] void should_register_scoped_attributed_type_as_scoped() => DescriptorsFor<FallbackScoped>().Single().Lifetime.ShouldEqual(ServiceLifetime.Scoped);
    [Fact] void should_not_register_type_already_registered() => DescriptorsFor<FallbackAlreadyRegistered>().Length.ShouldEqual(1);
    [Fact] void should_not_register_interface() => DescriptorsFor<IFallbackInterface>().ShouldBeEmpty();
    [Fact] void should_not_register_abstract_type() => DescriptorsFor<FallbackAbstract>().ShouldBeEmpty();
    [Fact] void should_not_register_static_type() => _services.Any(_ => _.ServiceType == typeof(FallbackStatic)).ShouldBeFalse();
    [Fact] void should_not_register_ignored_type() => DescriptorsFor<FallbackIgnored>().ShouldBeEmpty();
    [Fact] void should_not_register_type_with_primitive_constructor_parameter() => DescriptorsFor<FallbackWithPrimitive>().ShouldBeEmpty();
    [Fact] void should_not_register_type_with_record_constructor_parameter() => DescriptorsFor<FallbackWithRecord>().ShouldBeEmpty();
    [Fact] void should_not_register_exception_type() => DescriptorsFor<FallbackException>().ShouldBeEmpty();
    [Fact] void should_not_register_types_in_system_namespaces() => _services.Any(_ => _.ServiceType == typeof(string)).ShouldBeFalse();
}

public class FallbackPlain;

[Singleton]
public class FallbackSingleton;

[Scoped]
public class FallbackScoped;

public class FallbackAlreadyRegistered;

public interface IFallbackInterface;

public abstract class FallbackAbstract;

public static class FallbackStatic;

[IgnoreConvention]
public class FallbackIgnored;

public class FallbackWithPrimitive(int value)
{
    public int Value { get; } = value;
}

public record FallbackRecord(string Name);

public class FallbackWithRecord(FallbackRecord record)
{
    public FallbackRecord Record { get; } = record;
}

public class FallbackException : Exception;
