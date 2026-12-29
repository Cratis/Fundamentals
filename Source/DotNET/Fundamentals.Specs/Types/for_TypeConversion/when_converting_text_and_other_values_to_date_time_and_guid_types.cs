// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Types.for_TypeConversion;

public class when_converting_text_and_other_values_to_date_time_and_guid_types : Specification
{
    [Fact] void should_convert_utc_suffixed_string_to_date_time() =>
        ((DateTime)TypeConversion.Convert(typeof(DateTime), "2024-05-06T07:08:09Z")).ShouldEqual(new DateTime(2024, 5, 6, 7, 8, 9));

    [Fact] void should_treat_string_with_offset_as_universal_date_time() =>
        ((DateTime)TypeConversion.Convert(typeof(DateTime), "2024-05-06T07:08:09+02:00")).ToUniversalTime().ShouldEqual(new DateTime(2024, 5, 6, 5, 8, 9));

    [Fact] void should_convert_string_without_zone_to_date_time() =>
        ((DateTime)TypeConversion.Convert(typeof(DateTime), "2024-05-06T07:08:09")).ShouldEqual(new DateTime(2024, 5, 6, 7, 8, 9));

    [Fact] void should_convert_non_string_to_default_date_time() =>
        ((DateTime)TypeConversion.Convert(typeof(DateTime), 5)).ShouldEqual(default);

    [Fact] void should_throw_for_unparsable_date_time_string() =>
        Assert.ThrowsAny<Exception>(() => TypeConversion.Convert(typeof(DateTime), "not a date"));

    [Fact] void should_convert_string_to_date_only() =>
        ((DateOnly)TypeConversion.Convert(typeof(DateOnly), "2024-05-06")).ShouldEqual(new DateOnly(2024, 5, 6));

    [Fact] void should_convert_unparsable_to_default_date_only() =>
        ((DateOnly)TypeConversion.Convert(typeof(DateOnly), "nope")).ShouldEqual(default);

    [Fact] void should_convert_a_number_to_default_date_only() =>
        ((DateOnly)TypeConversion.Convert(typeof(DateOnly), 0)).ShouldEqual(default);

    [Fact] void should_convert_string_to_time_only() =>
        ((TimeOnly)TypeConversion.Convert(typeof(TimeOnly), "07:08:09")).ShouldEqual(new TimeOnly(7, 8, 9));

    [Fact] void should_convert_unparsable_to_default_time_only() =>
        ((TimeOnly)TypeConversion.Convert(typeof(TimeOnly), "nope")).ShouldEqual(default);

    [Fact] void should_convert_string_to_date_time_offset() =>
        ((DateTimeOffset)TypeConversion.Convert(typeof(DateTimeOffset), "2024-05-06T07:08:09+02:00")).ShouldEqual(new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2)));

    [Fact] void should_convert_unparsable_to_default_date_time_offset() =>
        ((DateTimeOffset)TypeConversion.Convert(typeof(DateTimeOffset), "nope")).ShouldEqual(default);

    [Fact] void should_convert_unparsable_to_default_time_span() =>
        ((TimeSpan)TypeConversion.Convert(typeof(TimeSpan), "nope")).ShouldEqual(default);

    [Fact] void should_convert_bytes_to_guid()
    {
        var guid = Guid.NewGuid();
        ((Guid)TypeConversion.Convert(typeof(Guid), guid.ToByteArray())).ShouldEqual(guid);
    }

    [Fact] void should_convert_unsupported_value_to_empty_guid() =>
        ((Guid)TypeConversion.Convert(typeof(Guid), 5)).ShouldEqual(Guid.Empty);

    [Fact] void should_convert_unsupported_value_to_empty_byte_array() =>
        ((byte[])TypeConversion.Convert(typeof(byte[]), 5)).ShouldBeEmpty();
}
