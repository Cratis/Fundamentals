// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Option;

public class when_reading_nullable_cases : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    void should_distinguish_a_present_null_from_absence(bool present)
    {
        var option = present ? Option<string?>.Some(null) : Option<string?>.None();

        option.TryGetValueCase(out var value).ShouldEqual(present);
        value.ShouldBeNull();
        option.TryGetNoneCase(out var unit).ShouldEqual(!present);
        unit.ShouldEqual(default);
    }
}
