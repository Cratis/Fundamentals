// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf.Types;

namespace Cratis.Monads.for_MonadTypes;

public class when_reading_case_types : Specification
{
    public static TheoryData<Type, Type[]> Cases => new()
    {
        { typeof(Result<string>), [typeof(None), typeof(string)] },
        { typeof(Result<int, string>), [typeof(int), typeof(string)] },
        { typeof(Option<int>), [typeof(int), typeof(None)] },
        { typeof(Catch), [typeof(None), typeof(Exception)] },
        { typeof(Catch<int>), [typeof(int), typeof(Exception)] },
        { typeof(Catch<int, string>), [typeof(int), typeof(string), typeof(Exception)] },
        { typeof(Result<int, int>), [typeof(int), typeof(int)] },
        { typeof(Catch<int, Exception>), [typeof(int), typeof(Exception), typeof(Exception)] },
        { typeof(Result<None, string>), [typeof(None), typeof(string)] },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    void should_return_the_case_types_in_index_order(Type type, Type[] expected) => MonadTypes.GetCaseTypes(type).ShouldEqual<Type>(expected);

    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(Result))]
    [InlineData(typeof(Option<>))]
    void should_reject_a_type_that_is_not_a_closed_monad(Type type) =>
        Assert.Throws<ArgumentException>("closedMonadType", () => MonadTypes.GetCaseTypes(type));
}
