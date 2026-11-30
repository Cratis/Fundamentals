// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Cratis.Serialization.for_DerivedTypeJsonConverter;

public class when_serializing_with_a_custom_object_contract : given.a_set_of_derived_type_families
{
    JsonElement result;

    void Establish() => options.TypeInfoResolver = new DefaultJsonTypeInfoResolver
    {
        Modifiers = { ExcludeProperty }
    };

    void Because() => result = JsonSerializer.SerializeToElement<IParent>(new WithCustomContract(), options);

    [Fact] void should_write_the_included_property() => result.GetProperty("name").GetString().ShouldEqual("visible");
    [Fact] void should_omit_the_excluded_property_without_calling_its_getter() => result.TryGetProperty("notWritten", out _).ShouldBeFalse();

    static void ExcludeProperty(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Type == typeof(WithCustomContract))
        {
            typeInfo.Properties.Remove(typeInfo.Properties.Single(_ => _.Name == nameof(WithCustomContract.NotWritten)));
        }
    }

    [DerivedType("parent")]
    record WithCustomContract : IParent
    {
        public string Name => "visible";
        public string NotWritten => throw new InvalidOperationException();
    }
}
