// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cratis.Serialization.for_DerivedTypeJsonConverter;

public class when_serializing_a_derived_type_without_an_object_contract : given.a_set_of_derived_type_families
{
    Exception result;

    void Because() => result = Catch.Exception(() => JsonSerializer.Serialize<IParent>(new CustomContract(), options));

    [Fact] void should_reject_the_value_without_reading_its_properties() => result.ShouldBeOfExactType<NotSupportedException>();

    class NoOpConverter : JsonConverter<CustomContract>
    {
        public override CustomContract? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => null;

        public override void Write(Utf8JsonWriter writer, CustomContract value, JsonSerializerOptions options) => writer.WriteNullValue();
    }

    [DerivedType("parent")]
    [JsonConverter(typeof(NoOpConverter))]
    record CustomContract : IParent
    {
        public string NotInContract => throw new InvalidOperationException();
    }
}
