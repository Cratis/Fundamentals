// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf.Types;

namespace Cratis.Monads.for_Option;

public class when_using_legacy_construction : Specification
{
    [Fact]
    void should_construct_a_present_option_from_a_value()
    {
        var option = new Option<int>(42);
        option.GetValue().ShouldEqual(42);
    }

    [Fact]
    void should_return_an_empty_option_from_the_none_marker() =>
        GetEmptyOption().HasValue.ShouldBeFalse();

    static Option<int> GetEmptyOption() => default(None);
}
