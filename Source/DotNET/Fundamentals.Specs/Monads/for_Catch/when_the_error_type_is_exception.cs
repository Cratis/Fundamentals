// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Catch;

public class when_the_error_type_is_exception : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    void should_allow_selecting_the_typed_error_without_using_the_exception_arm(bool useConvenienceFactory)
    {
        var error = new InvalidOperationException();
        var result = useConvenienceFactory ? Catch.FromError<int, Exception>(error) : Catch<int, Exception>.FromError(error);

        result.TryGetErrorCase(out var value).ShouldBeTrue();
        value.ShouldBeSame(error);
        result.TryGetExceptionCase(out _).ShouldBeFalse();
    }
}
