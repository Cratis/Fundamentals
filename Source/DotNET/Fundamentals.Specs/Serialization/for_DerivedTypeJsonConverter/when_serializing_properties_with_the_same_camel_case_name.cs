// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cratis.Serialization.for_DerivedTypeJsonConverter;

public class when_serializing_properties_with_the_same_camel_case_name : given.a_set_of_derived_type_families
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    void should_keep_each_keys_first_position_with_its_last_value(bool useCamelCase, bool ignoreCase)
    {
        IParent input = new ParentWithDuplicateNames("first", "second", "last", "final");
        var result = JsonSerializer.Serialize(input, CreateOptions(useCamelCase, ignoreCase));

        result.ShouldEqual("{\"foo\":\"last\",\"bar\":\"final\",\"_derivedTypeId\":\"parent\"}");
    }

    [Fact]
    void should_keep_both_properties_when_an_alias_matches_only_the_other_clr_name()
    {
        IParent input = new ParentWithAlias("first", "second");

        var result = JsonSerializer.SerializeToElement(input, CreateOptions(useCamelCase: true, ignoreCase: false));

        result.GetProperty("name").GetString().ShouldEqual("first");
        result.GetProperty("label").GetString().ShouldEqual("second");
    }

    JsonSerializerOptions CreateOptions(bool useCamelCase, bool ignoreCase) => new()
    {
        PropertyNamingPolicy = useCamelCase ? JsonNamingPolicy.CamelCase : null,
        PropertyNameCaseInsensitive = ignoreCase,
        Converters = { options.Converters.Single() }
    };

    [DerivedType("parent")]
    record ParentWithDuplicateNames(string Foo, string Bar, string foo, string bar) : IParent;

    [DerivedType("parent")]
    record ParentWithAlias(string Name, [property: JsonPropertyName(nameof(ParentWithAlias.Name))] string Label) : IParent;
}
