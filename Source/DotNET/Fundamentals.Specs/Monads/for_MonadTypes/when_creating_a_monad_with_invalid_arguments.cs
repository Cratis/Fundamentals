// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf;
using OneOf.Types;

namespace Cratis.Monads.for_MonadTypes;

public class when_creating_a_monad_with_invalid_arguments : Specification
{
    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(Result))]
    [InlineData(typeof(OneOf<int, string>))]
    [InlineData(typeof(Catch<>))]
    void should_reject_a_type_that_is_not_a_closed_monad(Type type) =>
        Assert.Throws<ArgumentException>("closedMonadType", () => MonadTypes.Create(type, 0, 42));

    [Theory]
    [InlineData(typeof(Catch), -1)]
    [InlineData(typeof(Catch), 2)]
    [InlineData(typeof(Catch<int, string>), 3)]
    void should_reject_an_out_of_range_case_index(Type type, int index) =>
        Assert.Throws<ArgumentException>("caseIndex", () => MonadTypes.Create(type, index, null));

    [Theory]
    [InlineData(typeof(Option<int>), 0, "42")]
    [InlineData(typeof(Option<int>), 0, null)]
    [InlineData(typeof(Option<int>), 1, null)]
    [InlineData(typeof(Result<int, string>), 0, 42L)]
    [InlineData(typeof(Catch), 0, 42)]
    [InlineData(typeof(Catch<int, string>), 2, "error")]
    void should_reject_a_value_that_does_not_match_the_case_type(Type type, int index, object? payload) =>
        Assert.Throws<ArgumentException>("value", () => MonadTypes.Create(type, index, payload));

    [Fact]
    void should_reject_a_null_type() => Assert.Throws<ArgumentNullException>("closedMonadType", () => MonadTypes.Create(null!, 0, default(None)));
}
