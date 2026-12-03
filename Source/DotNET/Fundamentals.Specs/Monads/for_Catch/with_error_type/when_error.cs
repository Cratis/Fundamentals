// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Catch.with_error_type;

public class when_error : Specification
{
    static Catch<int, TheErrorType> result;
    static Exception error;

    void Establish() => error = new Exception();

    void Because() => result = Catch<int, TheErrorType>.Faulted(error);

    [Fact] void should_not_be_success() => result.IsSuccess.ShouldBeFalse();
    [Fact] void should_not_have_result() => result.TryGetResult(out _).ShouldBeFalse();
    [Fact] void should_not_get_an_error() => result.TryGetError(out _).ShouldBeFalse();
    [Fact] void should_get_the_exception() => (result.TryGetException(out var actual), actual).ShouldEqual((true, error));
    [Fact] void should_have_the_error() => result.Match<object>(onSuccess: value => value, onError: errorType => errorType, onException: exception => exception).ShouldEqual(error);
}
