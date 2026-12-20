// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Nodes;
using Cratis.Json.for_ConceptAsJsonConverter;

namespace Cratis.Json.for_JsonValueExtensions;

public class when_converting_concept_holding_null_to_json_value : Specification
{
    JsonValue? result;

    void Because() => result = (new StringConcept("value") with { Value = null! }).ToJsonValue();

    [Fact] void should_return_null() => result.ShouldBeNull();
}
