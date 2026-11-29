// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf;

namespace Cratis.Monads.for_MonadTypes;

public class when_recognizing_monads : Specification
{
    [Theory]
    [InlineData(typeof(Result<>))]
    [InlineData(typeof(Result<,>))]
    [InlineData(typeof(Option<>))]
    [InlineData(typeof(Catch))]
    [InlineData(typeof(Catch<>))]
    [InlineData(typeof(Catch<,>))]
    [InlineData(typeof(Result<string>))]
    [InlineData(typeof(Result<int, string>))]
    [InlineData(typeof(Option<int>))]
    [InlineData(typeof(Catch<int>))]
    [InlineData(typeof(Catch<int, string>))]
    void should_recognize_the_supported_monads(Type type) => MonadTypes.IsMonad(type).ShouldBeTrue();

    [Theory]
    [InlineData(typeof(Result))]
    [InlineData(typeof(OneOf<int, string>))]
    [InlineData(typeof(OneOfBase<int, string>))]
    [InlineData(typeof(IMonadValue))]
    [InlineData(typeof(string))]
    void should_not_recognize_other_types_as_monads(Type type) => MonadTypes.IsMonad(type).ShouldBeFalse();
}
