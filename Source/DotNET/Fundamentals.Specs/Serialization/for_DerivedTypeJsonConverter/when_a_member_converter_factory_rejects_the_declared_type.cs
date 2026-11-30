// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cratis.Serialization.for_DerivedTypeJsonConverter;

public class when_a_member_converter_factory_rejects_the_declared_type : given.a_set_of_derived_type_families
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    void should_propagate_member_contract_failures_even_when_the_root_has_collisions(bool useCamelCase, bool rootHasCollision)
    {
        var failure = new InvalidOperationException();
        var serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = useCamelCase ? JsonNamingPolicy.CamelCase : null,
            Converters = { options.Converters.Single() }
        };
        serializerOptions.Converters.Add(new RejectingFactory(serializerOptions, failure));
        var member = new Member("not for serialization");
        var ordinaryParent = new ParentWithMember(member);
        IParent input = rootHasCollision ? new ParentWithCollision(member, "first", "last") : ordinaryParent;

        var polymorphicFailure = Catch.Exception(() => JsonSerializer.Serialize(input, serializerOptions));
        var concreteFailure = Catch.Exception(() => JsonSerializer.Serialize(ordinaryParent, serializerOptions));

        Assert.Same(failure, concreteFailure);
        Assert.Same(failure, polymorphicFailure);
    }

    interface IMember;

    record Member(string Content) : IMember;

    [DerivedType("parent")]
    record ParentWithMember(IMember Value) : IParent;

    [DerivedType("parent")]
    record ParentWithCollision(IMember Value, string Foo, string foo) : IParent;

    class RejectingFactory(JsonSerializerOptions originalOptions, InvalidOperationException failure) : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => typeToConvert == typeof(IMember);

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            Assert.Same(originalOptions, options);
            throw failure;
        }
    }
}
