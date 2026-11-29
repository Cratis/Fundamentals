// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Result.with_value;

public class when_error : Specification
{
    static Result<TheErrorType> result;
    static TheErrorType error;

    void Establish() => error = TheErrorType.SomeType;

    void Because() => result = Result<TheErrorType>.Failed(error);

    [Fact] void should_not_be_success() => result.IsSuccess.ShouldBeFalse();
    [Fact] void should_get_the_error() => (result.TryGetError(out var actual), actual).ShouldEqual((true, error));
    [Fact] void should_have_the_error() => result.Match<object>(_ => _, errorType => errorType).ShouldEqual(error);
}
