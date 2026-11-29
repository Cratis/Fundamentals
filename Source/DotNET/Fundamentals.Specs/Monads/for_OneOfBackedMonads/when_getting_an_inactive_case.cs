// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_OneOfBackedMonads;

public class when_getting_an_inactive_case : Specification
{
    public static TheoryData<Func<object?>> Cases => new()
    {
        () => Result<string>.Success().GetError(),
        () => Result<int, int>.Failed(42).GetResult(),
        () => Result<int, int>.Success(42).GetError(),
        () => Option<int>.None().GetValue(),
        () => Catch.Success().GetException(),
        () => Catch<int>.Failed(new InvalidOperationException()).GetResult(),
        () => Catch<int>.Success(42).GetException(),
        () => Catch<int, string>.Failed("error").GetResult(),
        () => Catch<int, string>.Success(42).GetError(),
        () => Catch<int, string>.Failed("error").GetException(),
    };

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_throw_an_invalid_operation_exception(Func<object?> getValue) => Assert.Throws<InvalidOperationException>(getValue);
}
