// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf.Types;

namespace Cratis.Monads.for_OneOfBackedMonads;

public class when_getting_an_active_case : Specification
{
    public static TheoryData<object?, object?> Cases
    {
        get
        {
            var exception = new InvalidOperationException("failure");
            return new()
            {
                { Result<string>.Failed("error").GetError(), "error" },
                { Result<int, int>.Success(42).GetResult(), 42 },
                { Result<int, int>.Failed(43).GetError(), 43 },
                { Option<int>.Some(42).GetValue(), 42 },
                { Option<string?>.Some(null).GetValue(), null },
                { Option<None>.Some(default).GetValue(), default(None) },
                { Catch.Failed(exception).GetException(), exception },
                { Catch<int>.Success(42).GetResult(), 42 },
                { Catch<int>.Failed(exception).GetException(), exception },
                { Catch<int, string>.Success(42).GetResult(), 42 },
                { Catch<int, string>.Failed("error").GetError(), "error" },
                { Catch<int, string>.Failed(exception).GetException(), exception },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_return_the_payload(object? value, object? expected) => value.ShouldEqual(expected);
}
