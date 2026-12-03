// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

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
                { Result<int>.Success(), Result<Unit, int>.Success(default) },
                { Result<int>.Failed(42), Result<Unit, int>.Failed(42) },
                { Result<Unit>.Success(), Option<Unit>.Some(default) },
                { Result<Unit>.Failed(default), Option<Unit>.None() },
                { Result<Exception>.Success(), Catch.Success() },
                { Result<Exception>.Failed(error), Catch.Failed(error) },
                { Result<Exception>.Success(), Catch<Unit>.Success(default) },
                { Result<Exception>.Failed(error), Catch<Unit>.Failed(error) },
                { Result<int, Unit>.Success(42), (Option<int>)42 },
                { Result<int, Unit>.Failed(default), Option<int>.None() },
                { Result<Unit, Exception>.Success(default), Catch.Success() },
                { Result<Unit, Exception>.Failed(error), Catch.Failed(error) },
                { Result<int, Exception>.Success(42), Catch<int>.Success(42) },
                { Result<int, Exception>.Failed(error), Catch<int>.Failed(error) },
                { Catch.Success(), Catch<Unit>.Success(default) },
                { Catch.Failed(error), Catch<Unit>.Failed(error) },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_not_compare_equally_for_matching_cases(object left, object right)
    {
        left.Equals(right).ShouldBeFalse();
        right.Equals(left).ShouldBeFalse();
    }
}
