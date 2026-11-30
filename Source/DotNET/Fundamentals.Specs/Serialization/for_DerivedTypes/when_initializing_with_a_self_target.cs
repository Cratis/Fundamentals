// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Serialization.for_DerivedTypes;

public class when_initializing_with_a_self_target : given.derived_types
{
    interface ITarget;

    [DerivedType("self-target", typeof(SelfTarget))]
    record SelfTarget : ITarget;

    Exception result;

    protected override IEnumerable<Type> ProvideDerivedTypes() => [typeof(SelfTarget)];

    void Because() => result = Catch.Exception(() => _ = new DerivedTypes(types.Object));

    [Fact] void should_reject_the_target() => result.ShouldBeOfExactType<TargetTypeMismatchForDerivedType>();
}
