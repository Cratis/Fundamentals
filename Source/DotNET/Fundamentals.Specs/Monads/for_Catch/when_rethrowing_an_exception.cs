// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace Cratis.Monads.for_Catch;

public class when_rethrowing_an_exception : Specification
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    void should_rethrow_the_same_exception_with_its_original_stack_trace(int genericArity)
    {
        var exception = Assert.Throws<InvalidOperationException>(ThrowFromOrigin);
        Action rethrow = genericArity switch
        {
            0 => Catch.Failed(exception).RethrowError,
            1 => Catch<int>.Failed(exception).RethrowError,
            _ => Catch<int, string>.Faulted(exception).RethrowError,
        };

        var thrown = Assert.Throws<InvalidOperationException>(rethrow);

        Assert.Same(exception, thrown);
        Assert.Contains(nameof(ThrowFromOrigin), thrown.StackTrace);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ThrowFromOrigin() => throw new InvalidOperationException("failure");
}
