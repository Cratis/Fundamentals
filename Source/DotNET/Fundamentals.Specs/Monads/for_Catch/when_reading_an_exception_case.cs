// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Catch;

public class when_reading_an_exception_case : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    void should_detect_the_active_case_even_when_the_exception_payload_is_null(bool hasException)
    {
        var exception = hasException ? new InvalidOperationException() : null;
        var result = Catch.Faulted(exception!);

        result.TryGetExceptionCase(out var payload).ShouldBeTrue();
        payload.ShouldBeSame(exception);
        result.TryGetSuccessCase(out _).ShouldBeFalse();
        result.TryGetException(out _).ShouldEqual(hasException);
    }
}
