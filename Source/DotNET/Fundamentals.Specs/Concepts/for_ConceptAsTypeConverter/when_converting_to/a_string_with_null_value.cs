// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_ConceptAsTypeConverter.when_converting_to;

public class a_string_with_null_value : given.a_concept_as_type_converter
{
    object? _result;

    void Because() => _result = converter.ConvertTo(null, typeof(string));

    [Fact] void should_return_null() => _result.ShouldBeNull();
}
