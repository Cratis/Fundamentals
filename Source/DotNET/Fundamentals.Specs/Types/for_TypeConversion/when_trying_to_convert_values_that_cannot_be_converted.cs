// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Cratis.Types.for_TypeConversion;

public class when_trying_to_convert_values_that_cannot_be_converted : Specification
{
    const string Text = "not a value!";

    static readonly Type[] _formattedTypes = [typeof(DateOnly), typeof(TimeOnly), typeof(DateTime), typeof(DateTimeOffset), typeof(TimeSpan), typeof(Guid)];

    readonly List<object?> _results = [];
    Type[] _convertedFromText;
    Type[] _convertedFromJsonElement;
    Type[] _convertedFromJsonValue;
    Type[] _convertedFromUnsupportedValue;
    bool _jsonTimestampForDateConcept;
    bool _jsonNumberForDateConcept;
    bool _jsonBooleanForDateConcept;
    bool _numberOutsideRange;
    bool _bytesOfWrongLength;
    bool _sequenceThatIsNotBytes;
    bool _nullForTypeThatDoesNotAcceptNull;

    void Because()
    {
        _convertedFromText = Converted([.. _formattedTypes, typeof(int), typeof(byte[]), typeof(DayOfWeek), typeof(Version), typeof(DateOnly?)], Text);
        _convertedFromJsonElement = Converted([.. _formattedTypes, typeof(DueDate)], JsonSerializer.SerializeToElement(Text));
        _convertedFromJsonValue = Converted(_formattedTypes, JsonValue.Create(Text));
        _convertedFromUnsupportedValue = Converted([typeof(DateTime), typeof(Guid), typeof(byte[])], new object());
        _jsonTimestampForDateConcept = TryConvert(typeof(DueDate), JsonSerializer.SerializeToElement("2024-05-06T07:08:09Z"));
        _jsonNumberForDateConcept = TryConvert(typeof(DueDate), JsonSerializer.SerializeToElement(5));
        _jsonBooleanForDateConcept = TryConvert(typeof(DueDate), JsonSerializer.SerializeToElement(true));
        _numberOutsideRange = TryConvert(typeof(byte), 1000);
        _bytesOfWrongLength = TryConvert(typeof(Guid), new byte[] { 1, 2, 3 });
        _sequenceThatIsNotBytes = TryConvert(typeof(byte[]), new object[] { 1, Text });
        _nullForTypeThatDoesNotAcceptNull = TryConvert(typeof(DateOnly), null);
    }

    [Fact] void should_not_convert_text() => _convertedFromText.ShouldBeEmpty();
    [Fact] void should_not_convert_a_json_element() => _convertedFromJsonElement.ShouldBeEmpty();
    [Fact] void should_not_convert_a_json_value() => _convertedFromJsonValue.ShouldBeEmpty();
    [Fact] void should_not_convert_an_unsupported_value() => _convertedFromUnsupportedValue.ShouldBeEmpty();
    [Fact] void should_not_convert_a_json_timestamp_to_a_date_concept() => _jsonTimestampForDateConcept.ShouldBeFalse();
    [Fact] void should_not_convert_a_json_number_to_a_date_concept() => _jsonNumberForDateConcept.ShouldBeFalse();
    [Fact] void should_not_convert_a_json_boolean_to_a_date_concept() => _jsonBooleanForDateConcept.ShouldBeFalse();
    [Fact] void should_not_convert_a_number_outside_the_range_of_the_type() => _numberOutsideRange.ShouldBeFalse();
    [Fact] void should_not_convert_bytes_of_the_wrong_length_to_a_guid() => _bytesOfWrongLength.ShouldBeFalse();
    [Fact] void should_not_convert_a_sequence_that_does_not_hold_bytes() => _sequenceThatIsNotBytes.ShouldBeFalse();
    [Fact] void should_not_convert_null_when_the_type_does_not_accept_null() => _nullForTypeThatDoesNotAcceptNull.ShouldBeFalse();
    [Fact] void should_give_no_results() => _results.Where(_ => _ is not null).ShouldBeEmpty();

    Type[] Converted(Type[] types, object? value) => [.. types.Where(type => TryConvert(type, value))];

    bool TryConvert(Type type, object? value)
    {
        var converted = TypeConversion.TryConvert(type, value, out var result);
        _results.Add(result);
        return converted;
    }
}
