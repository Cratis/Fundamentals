// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Concepts;

namespace Cratis.Types.for_TypeConversion;

public class when_trying_to_convert_values_that_can_be_converted : Specification
{
    static readonly Guid _guid = Guid.Parse("7f0c9f5e-6f0b-4b53-9d0b-0a5a4b1f3c11");

    Attempt _textToDateOnly;
    Attempt _textWithTheDefaultDateToDateOnly;
    Attempt _textToNullableDateOnly;
    Attempt _textToTimeOnly;
    Attempt _textWithAZeroDurationToTimeSpan;
    Attempt _textToDateTimeOffset;
    Attempt _textToGuid;
    Attempt _textToANumber;
    Attempt _aConceptToItsValue;
    Attempt _aConceptThatHoldsAConceptToTheInnerConcept;
    Attempt _jsonTextToDateOnly;
    Attempt _jsonTextToAConcept;
    Attempt _nullForATypeThatAcceptsNull;
    Attempt _jsonNullForATypeThatAcceptsNull;

    void Because()
    {
        _textToDateOnly = TryConvert(typeof(DateOnly), "2024-05-06");
        _textWithTheDefaultDateToDateOnly = TryConvert(typeof(DateOnly), "0001-01-01");
        _textToNullableDateOnly = TryConvert(typeof(DateOnly?), "2024-05-06");
        _textToTimeOnly = TryConvert(typeof(TimeOnly), "07:08:09");
        _textWithAZeroDurationToTimeSpan = TryConvert(typeof(TimeSpan), "00:00:00");
        _textToDateTimeOffset = TryConvert(typeof(DateTimeOffset), "2024-05-06T07:08:09+02:00");
        _textToGuid = TryConvert(typeof(Guid), _guid.ToString());
        _textToANumber = TryConvert(typeof(int), "42");
        _aConceptToItsValue = TryConvert(typeof(Guid), new GuidConcept(_guid));
        _aConceptThatHoldsAConceptToTheInnerConcept = TryConvert(typeof(GuidConcept), new ConceptAs<GuidConcept>(new(_guid)));
        _jsonTextToDateOnly = TryConvert(typeof(DateOnly), JsonSerializer.SerializeToElement("2024-05-06"));
        _jsonTextToAConcept = TryConvert(typeof(DueDate), JsonSerializer.SerializeToElement("2024-05-06"));
        _nullForATypeThatAcceptsNull = TryConvert(typeof(DateOnly?), null);
        _jsonNullForATypeThatAcceptsNull = TryConvert(typeof(string), JsonSerializer.SerializeToElement<string?>(null));
    }

    [Fact] void should_convert_text_to_date_only() => _textToDateOnly.ShouldEqual(new(true, new DateOnly(2024, 5, 6)));
    [Fact] void should_convert_text_with_the_default_date_to_date_only() => _textWithTheDefaultDateToDateOnly.ShouldEqual(new(true, default(DateOnly)));
    [Fact] void should_convert_text_to_nullable_date_only() => _textToNullableDateOnly.ShouldEqual(new(true, new DateOnly(2024, 5, 6)));
    [Fact] void should_convert_text_to_time_only() => _textToTimeOnly.ShouldEqual(new(true, new TimeOnly(7, 8, 9)));
    [Fact] void should_convert_text_with_a_zero_duration_to_time_span() => _textWithAZeroDurationToTimeSpan.ShouldEqual(new(true, TimeSpan.Zero));
    [Fact] void should_convert_text_to_date_time_offset() => _textToDateTimeOffset.ShouldEqual(new(true, new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2))));
    [Fact] void should_convert_text_to_guid() => _textToGuid.ShouldEqual(new(true, _guid));
    [Fact] void should_convert_text_to_a_number() => _textToANumber.ShouldEqual(new(true, 42));
    [Fact] void should_convert_a_concept_to_its_value() => _aConceptToItsValue.ShouldEqual(new(true, _guid));
    [Fact] void should_convert_a_concept_that_holds_a_concept_to_the_inner_concept() => _aConceptThatHoldsAConceptToTheInnerConcept.ShouldEqual(new(true, new GuidConcept(_guid)));
    [Fact] void should_convert_json_text_to_date_only() => _jsonTextToDateOnly.ShouldEqual(new(true, new DateOnly(2024, 5, 6)));
    [Fact] void should_convert_json_text_to_a_concept() => _jsonTextToAConcept.ShouldEqual(new(true, new DueDate(new DateOnly(2024, 5, 6))));
    [Fact] void should_convert_null_for_a_type_that_accepts_null() => _nullForATypeThatAcceptsNull.ShouldEqual(new(true, null));
    [Fact] void should_convert_json_null_for_a_type_that_accepts_null() => _jsonNullForATypeThatAcceptsNull.ShouldEqual(new(true, null));

    static Attempt TryConvert(Type type, object? value) => new(TypeConversion.TryConvert(type, value, out var result), result);

    record struct Attempt(bool Converted, object? Result);
}
