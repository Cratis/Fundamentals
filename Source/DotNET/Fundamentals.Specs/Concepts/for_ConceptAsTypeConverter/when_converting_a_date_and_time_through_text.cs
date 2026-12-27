// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_ConceptAsTypeConverter;

public class when_converting_a_date_and_time_through_text : Specification
{
    static readonly DateTime _local = new(2024, 6, 1, 12, 30, 45, DateTimeKind.Local);
    static readonly DateTime _unspecified = new(2024, 6, 1, 12, 30, 45, DateTimeKind.Unspecified);
    ConceptAsTypeConverter<MomentConcept, DateTime> _converter;
    DateTime _localResult;
    DateTime _unspecifiedResult;
    DateTime _writtenInAnotherTimeZoneResult;

    void Establish() => _converter = new();

    void Because()
    {
        _localResult = Read(_converter.ConvertToInvariantString(new MomentConcept(_local)));
        _unspecifiedResult = Read(_converter.ConvertToInvariantString(new MomentConcept(_unspecified)));
        _writtenInAnotherTimeZoneResult = Read("2024-06-01T12:30:45.0000000+05:30");
    }

    [Fact] void should_keep_the_point_in_time_of_a_local_value() => _localResult.ToUniversalTime().ShouldEqual(_local.ToUniversalTime());
    [Fact] void should_read_a_local_value_as_local() => _localResult.Kind.ShouldEqual(DateTimeKind.Local);
    [Fact] void should_keep_the_clock_time_of_an_unspecified_value() => _unspecifiedResult.ShouldEqual(_unspecified);
    [Fact] void should_read_an_unspecified_value_as_local() => _unspecifiedResult.Kind.ShouldEqual(DateTimeKind.Local);
    [Fact] void should_keep_the_point_in_time_of_a_value_written_in_another_time_zone() => _writtenInAnotherTimeZoneResult.ToUniversalTime().ShouldEqual(new DateTime(2024, 6, 1, 7, 0, 45, DateTimeKind.Utc));

    DateTime Read(string text) => ((MomentConcept)_converter.ConvertFromInvariantString(text)!).Value;

    record MomentConcept(DateTime Value) : ConceptAs<DateTime>(Value);
}
