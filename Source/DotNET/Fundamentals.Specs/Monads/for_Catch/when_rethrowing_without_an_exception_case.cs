// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Catch;

public class when_rethrowing_without_an_exception_case : Specification
{
    public static TheoryData<Action> Cases => new()
    {
        Catch.Success().RethrowError,
        Catch<int>.Success(42).RethrowError,
        Catch<int, Exception>.Success(42).RethrowError,
        Catch<int, InvalidOperationException>.Failed(new InvalidOperationException()).RethrowError,
    };

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_not_throw(Action rethrow) => Record.Exception(rethrow).ShouldBeNull();
}
