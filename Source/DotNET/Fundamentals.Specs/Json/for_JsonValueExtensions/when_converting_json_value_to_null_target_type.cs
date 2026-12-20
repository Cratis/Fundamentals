// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Nodes;

namespace Cratis.Json.for_JsonValueExtensions;

public class when_converting_json_value_to_null_target_type : Specification
{
    object? result;

    void Because() => result = JsonValue.Create(42).ToTargetTypeValue(null!);

    [Fact] void should_return_null() => result.ShouldBeNull();
}
