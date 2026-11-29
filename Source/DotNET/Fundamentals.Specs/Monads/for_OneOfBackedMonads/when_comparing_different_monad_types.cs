// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf;
using OneOf.Types;

namespace Cratis.Monads.for_OneOfBackedMonads;

public class when_comparing_different_monad_types : Specification
{
    public static TheoryData<object, object> Cases
    {
        get
        {
            var error = new InvalidOperationException("failure");
            return new()
            {
                { Result<int>.Success(), Result<None, int>.Success(default) },
                { Result<int>.Failed(42), Result<None, int>.Failed(42) },
                { Result<None>.Success(), new Option<None>(OneOf<None, None>.FromT0(default)) },
                { Result<None>.Failed(default), Option<None>.None() },
                { Result<Exception>.Success(), Catch.Success() },
                { Result<Exception>.Failed(error), Catch.Failed(error) },
                { Result<Exception>.Success(), Catch<None>.Success(default) },
                { Result<Exception>.Failed(error), Catch<None>.Failed(error) },
                { Result<int, None>.Success(42), (Option<int>)42 },
                { Result<int, None>.Failed(default), Option<int>.None() },
                { Result<None, Exception>.Success(default), Catch.Success() },
                { Result<None, Exception>.Failed(error), Catch.Failed(error) },
                { Result<int, Exception>.Success(42), Catch<int>.Success(42) },
                { Result<int, Exception>.Failed(error), Catch<int>.Failed(error) },
                { Catch.Success(), Catch<None>.Success(default) },
                { Catch.Failed(error), Catch<None>.Failed(error) },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_compare_and_hash_equally_for_matching_cases(object left, object right)
    {
        left.Equals(right).ShouldBeTrue();
        right.Equals(left).ShouldBeTrue();
        left.GetHashCode().ShouldEqual(right.GetHashCode());
    }
}
