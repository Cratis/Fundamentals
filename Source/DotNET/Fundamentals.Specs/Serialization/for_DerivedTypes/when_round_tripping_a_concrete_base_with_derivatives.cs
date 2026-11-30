// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Cratis.Serialization.for_DerivedTypes;

public class when_round_tripping_a_concrete_base_with_derivatives : given.derived_types
{
    JsonSerializerOptions writeOptions;
    JsonSerializerOptions readOptions;
    Root input;
    Root[] results;
    int concreteContractsResolved;

    protected override IEnumerable<Type> ProvideDerivedTypes() => [typeof(Branch), typeof(Leaf)];

    void Establish()
    {
        writeOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        writeOptions.Converters.Add(new DerivedTypeJsonConverterFactory(new DerivedTypes(types.Object)));
        readOptions = new JsonSerializerOptions(writeOptions)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { CountConcreteContracts } }
        };
        input = new Branch("branch", new Leaf("leaf"));
    }

    void Because()
    {
        var json = JsonSerializer.Serialize(input, writeOptions);
        results = [JsonSerializer.Deserialize<Root>(json, readOptions), JsonSerializer.Deserialize<Root>(json, readOptions)];
    }

    [Fact] void should_restore_the_selected_type_and_its_polymorphic_child_each_time() => results.SequenceEqual([input, input]).ShouldBeTrue();
    [Fact] void should_resolve_the_concrete_root_contract_only_once() => concreteContractsResolved.ShouldEqual(1);

    void CountConcreteContracts(JsonTypeInfo contract)
    {
        if (contract.Type == typeof(Branch) && contract.Kind == JsonTypeInfoKind.Object)
        {
            concreteContractsResolved++;
        }
    }

    public interface ITarget;

    public record Root(string Name) : ITarget;

    [DerivedType("concrete-family-branch")]
    public record Branch(string Name, Branch? Child) : Root(Name);

    [DerivedType("concrete-family-leaf")]
    public record Leaf(string Name) : Branch(Name, null);
}
