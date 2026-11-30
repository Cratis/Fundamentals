// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Serialization.for_DerivedTypeJsonConverter;

public class when_round_tripping_with_a_dictionary_key_policy : given.a_set_of_derived_type_families
{
    const string legacy_json = """{"child":{"someValue":"nested","oldTypeId":"child"},"oldTypeId":"parent"}""";

    IParent input;
    IParent roundTrip;
    IParent legacy;

    void Establish()
    {
        options.DictionaryKeyPolicy = new RenameDiscriminator();
        input = new Parent(new Child("nested"));
    }

    void Because()
    {
        roundTrip = JsonSerializer.Deserialize<IParent>(JsonSerializer.Serialize(input, options), options);
        legacy = JsonSerializer.Deserialize<IParent>(legacy_json, options);
    }

    [Fact] void should_round_trip_the_value() => roundTrip.ShouldEqual(input);
    [Fact] void should_read_legacy_discriminators() => legacy.ShouldEqual(input);

    sealed class RenameDiscriminator : JsonNamingPolicy
    {
        public override string ConvertName(string name) => name == DerivedTypeJsonConverter<object>.DerivedTypeIdProperty ? "oldTypeId" : name;
    }
}
