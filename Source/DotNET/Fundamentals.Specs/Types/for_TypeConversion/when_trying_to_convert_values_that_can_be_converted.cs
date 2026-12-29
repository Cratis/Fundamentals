// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Types.for_TypeConversion;

public class when_trying_to_convert_values_that_can_be_converted : Specification
{
    static readonly Guid _guid = Guid.Parse("7f0c9f5e-6f0b-4b53-9d0b-0a5a4b1f3c11");

    [Fact] void should_convert_text_to_date_only() => ShouldConvert(typeof(DateOnly), "2024-05-06", new DateOnly(2024, 5, 6));
    [Fact] void should_convert_text_with_the_default_date_to_date_only() => ShouldConvert(typeof(DateOnly), "0001-01-01", default(DateOnly));
    [Fact] void should_convert_text_to_nullable_date_only() => ShouldConvert(typeof(DateOnly?), "2024-05-06", new DateOnly(2024, 5, 6));
    [Fact] void should_convert_text_to_time_only() => ShouldConvert(typeof(TimeOnly), "07:08:09", new TimeOnly(7, 8, 9));
    [Fact] void should_convert_text_with_a_zero_duration_to_time_span() => ShouldConvert(typeof(TimeSpan), "00:00:00", TimeSpan.Zero);
    [Fact] void should_convert_text_to_date_time_offset() => ShouldConvert(typeof(DateTimeOffset), "2024-05-06T07:08:09+02:00", new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2)));
    [Fact] void should_convert_text_to_guid() => ShouldConvert(typeof(Guid), _guid.ToString(), _guid);
    [Fact] void should_convert_a_concept_to_its_value() => ShouldConvert(typeof(Guid), new GuidConcept(_guid), _guid);
    [Fact] void should_convert_text_to_a_number() => ShouldConvert(typeof(int), "42", 42);
    [Fact] void should_convert_a_json_text_to_date_only() => ShouldConvert(typeof(DateOnly), JsonSerializer.SerializeToElement("2024-05-06"), new DateOnly(2024, 5, 6));
    [Fact] void should_keep_a_value_that_already_has_the_type() => ShouldConvert(typeof(DateOnly), new DateOnly(2024, 5, 6), new DateOnly(2024, 5, 6));
    [Fact] void should_convert_null_for_a_type_that_accepts_null() => ShouldConvert(typeof(DateOnly?), null, null);
    [Fact] void should_convert_json_null_for_a_type_that_accepts_null() => ShouldConvert(typeof(string), JsonSerializer.SerializeToElement<string?>(null), null);

    static void ShouldConvert(Type type, object? value, object? expected)
    {
        TypeConversion.TryConvert(type, value, out var result).ShouldBeTrue();
        result.ShouldEqual(expected);
    }
}
