// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;

namespace Cratis.DependencyInjection.for_ServiceCollectionExtensions;

public class when_reporting_reflection_ambiguity : Specification
{
    List<ConventionBindingDecision> _decisions;
    IServiceCollection _services;

    void Establish()
    {
        _decisions = [];
        _services = new ServiceCollection();
    }

    void Because() => ServiceCollectionExtensions.AddBindingsByConventionUsingReflectionFallback(_services, _decisions.Add);

    ConventionBindingDecision Ambiguous => _decisions.Single(_ => _.Service == typeof(IReflectionAmbiguous).AssemblyQualifiedName);

    [Fact] void should_report_ambiguous_without_lifetime() => (Ambiguous.Reason, Ambiguous.Lifetime, Ambiguous.Source).ShouldEqual((ConventionBindingReason.Ambiguous, null, ConventionBindingSource.Reflection));
    [Fact] void should_list_all_competitors() => Ambiguous.Implementations.Count.ShouldEqual(2);
    [Fact] void should_not_register_the_service() => _services.Any(_ => _.ServiceType == typeof(IReflectionAmbiguous)).ShouldBeFalse();
}

public interface IReflectionAmbiguous;

public class ReflectionAmbiguous : IReflectionAmbiguous;

public class ReflectionAmbiguousOther : IReflectionAmbiguous;
