// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Concepts;

namespace Cratis.Json.for_ComplexKeyDictionaryJsonConverterFactory;

public class when_serializing_and_deserializing_read_only_dictionary_with_concept_key : Specification
{
    JsonSerializerOptions _options;
    Dictionary<PropertyPath, int> _dictionary;
    string _json;
    string _jsonForDictionary;
    IReadOnlyDictionary<PropertyPath, int> _deserialized;

    void Establish()
    {
        _options = new JsonSerializerOptions
        {
            Converters =
            {
                new ComplexKeyDictionaryJsonConverterFactory(),
                new EnumerableConceptAsJsonConverterFactory(),
                new ConceptAsJsonConverterFactory()
            }
        };

        _dictionary = new()
        {
            [new("spec.name")] = 1,
            [new("spec.version")] = 2
        };
    }

    void Because()
    {
        _json = JsonSerializer.Serialize(new WithReadOnlyDictionary(_dictionary), _options);
        _jsonForDictionary = JsonSerializer.Serialize(new WithDictionary(_dictionary), _options);
        _deserialized = JsonSerializer.Deserialize<WithReadOnlyDictionary>(_json, _options)!.Items;
    }

    [Fact] void should_write_the_same_as_for_a_dictionary() => _json.ShouldEqual(_jsonForDictionary);
    [Fact] void should_deserialize_all_items() => _deserialized.Count.ShouldEqual(2);
    [Fact] void should_deserialize_first_item() => _deserialized[new PropertyPath("spec.name")].ShouldEqual(1);
    [Fact] void should_deserialize_second_item() => _deserialized[new PropertyPath("spec.version")].ShouldEqual(2);

    public record PropertyPath(string Value) : ConceptAs<string>(Value);

    public record WithReadOnlyDictionary(IReadOnlyDictionary<PropertyPath, int> Items);

    public record WithDictionary(IDictionary<PropertyPath, int> Items);
}
