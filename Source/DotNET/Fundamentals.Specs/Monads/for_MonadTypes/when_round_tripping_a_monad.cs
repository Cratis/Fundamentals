// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_MonadTypes;

public class when_round_tripping_a_monad : Specification
{
    public static TheoryData<IMonadValue, int, object?> Cases
    {
        get
        {
            var exception = new InvalidOperationException("failure");
            return new()
            {
                { Result<string>.Success(), 0, default(Unit) },
                { Result<string>.Failed("error"), 1, "error" },
                { Result<int, string>.Success(42), 0, 42 },
                { Result<int, string>.Failed("error"), 1, "error" },
                { Option<int>.Some(42), 0, 42 },
                { Option<int>.None(), 1, default(Unit) },
                { Catch.Success(), 0, default(Unit) },
                { Catch.Failed(exception), 1, exception },
                { Catch<int>.Success(42), 0, 42 },
                { Catch<int>.Failed(exception), 1, exception },
                { Catch<int, string>.Success(42), 0, 42 },
                { Catch<int, string>.Failed("error"), 1, "error" },
                { Catch<int, string>.Faulted(exception), 2, exception },
                { Result<int, int>.Success(42), 0, 42 },
                { Result<int, int>.Failed(42), 1, 42 },
                { Catch<int, Exception>.Failed(exception), 1, exception },
                { Catch<int, Exception>.Faulted(exception), 2, exception },
                { Option<Unit>.Some(default), 0, default(Unit) },
                { Option<Unit>.None(), 1, default(Unit) },
                { Option<string?>.Some(null), 0, null },
                { Result<int?, string>.Success(null), 0, null },
                { Result<int?, string>.Success(42), 0, 42 },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_preserve_the_type_case_and_value(IMonadValue original, int index, object? value)
    {
        original.CaseIndex.ShouldEqual(index);
        original.Value.ShouldEqual(value);

        var created = (IMonadValue)MonadTypes.Create(original.GetType(), original.CaseIndex, original.Value);

        created.GetType().ShouldEqual(original.GetType());
        created.CaseIndex.ShouldEqual(index);
        created.Value.ShouldEqual(value);
    }
}
