// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Concepts;

namespace Cratis.Json.for_ConceptAsJsonConverter;

public class when_round_tripping_a_structured_concept : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_restore_the_value(bool useArrayConverter)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new ConceptAsJsonConverterFactory());
        if (useArrayConverter)
        {
            options.Converters.Add(new DimensionsAsArray());
        }

        var input = new DimensionsConcept(new Dimensions(3, 5));
        var result = JsonSerializer.Deserialize<DimensionsConcept>(JsonSerializer.Serialize(input, options), options);

        result.ShouldEqual(input);
    }

    record DimensionsConcept(Dimensions Value) : ConceptAs<Dimensions>(Value);

    record Dimensions(int Width, int Height) : IComparable
    {
        public int CompareTo(object? obj) => obj is Dimensions other ? (Width, Height).CompareTo((other.Width, other.Height)) : 1;
    }

    class DimensionsAsArray : JsonConverter<Dimensions>
    {
        public override Dimensions Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var values = JsonSerializer.Deserialize<int[]>(ref reader, options)!;
            return new Dimensions(values[0], values[1]);
        }

        public override void Write(Utf8JsonWriter writer, Dimensions value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, new[] { value.Width, value.Height }, options);
    }
}
