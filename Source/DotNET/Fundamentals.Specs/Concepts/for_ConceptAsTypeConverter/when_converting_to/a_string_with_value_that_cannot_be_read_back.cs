// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_ConceptAsTypeConverter.when_converting_to;

public class a_string_with_value_that_cannot_be_read_back : Specification
{
    ConceptAsTypeConverter<PairConcept, (int, int)> _converter;
    object? _result;

    void Establish() => _converter = new();

    void Because() => _result = _converter.ConvertTo(new PairConcept((1, 2)), typeof(string));

    [Fact] void should_return_the_value_itself() => _result.ShouldEqual((1, 2));

    record PairConcept((int, int) Value) : ConceptAs<(int, int)>(Value);
}
