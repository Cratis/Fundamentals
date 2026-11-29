// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Catch.with_error_type;

public class when_value : Specification
{
    static Catch<int, TheErrorType> result;
    static int value;

    void Establish() => value = 42;

    void Because() => result = Catch<int, TheErrorType>.Success(value);

    [Fact] void should_be_success() => result.IsSuccess.ShouldBeTrue();
    [Fact] void should_get_the_result() => (result.TryGetResult(out var actual), actual).ShouldEqual((true, value));
    [Fact] void should_not_get_an_error() => result.TryGetError(out _).ShouldBeFalse();
    [Fact] void should_not_get_an_exception() => result.TryGetException(out _).ShouldBeFalse();
    [Fact] void should_have_the_value() => result.Match<object>(_ => _, errorType => errorType, error => error).ShouldEqual(value);
}
