// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;

namespace Cratis.Serialization.for_DerivedTypes;

public class when_round_tripping_a_concrete_base_with_derivatives : given.derived_types
{
    JsonSerializerOptions options;
    Root input;
    Root result;

    protected override IEnumerable<Type> ProvideDerivedTypes() => [typeof(Branch), typeof(Leaf)];

    void Establish()
    {
        options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new DerivedTypeJsonConverterFactory(new DerivedTypes(types.Object)));
        input = new Branch("branch", new Leaf("leaf"));
    }

    void Because() => result = JsonSerializer.Deserialize<Root>(JsonSerializer.Serialize(input, options), options);

    [Fact] void should_restore_the_selected_type_and_its_polymorphic_child() => result.ShouldEqual(input);

    public interface ITarget;

    public record Root(string Name) : ITarget;

    [DerivedType("concrete-family-branch")]
    public record Branch(string Name, Branch? Child) : Root(Name);

    [DerivedType("concrete-family-leaf")]
    public record Leaf(string Name) : Branch(Name, null);
}
