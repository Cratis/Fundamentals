// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_ConceptAsTypeConverter.when_converting_from;

public class with_string_value_for_an_unknown_enum_member : Specification
{
    ConceptAsTypeConverter<WeekdayConcept, DayOfWeek> _converter;
    Exception _exception;

    void Establish() => _converter = new();

    void Because() => _exception = Catch.Exception(() => _converter.ConvertFrom("Someday"));

    [Fact] void should_fail() => _exception.ShouldNotBeNull();

    record WeekdayConcept(DayOfWeek Value) : ConceptAs<DayOfWeek>(Value);
}
