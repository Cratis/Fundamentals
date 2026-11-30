// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cratis.Serialization.for_DerivedTypeJsonConverter;

public class when_serializing_overridden_properties : given.a_set_of_derived_type_families
{
    JsonElement plain;
    JsonElement polymorphic;

    void Because()
    {
        plain = JsonSerializer.SerializeToElement(new WithOverrides(throwOnRead: false));
        polymorphic = JsonSerializer.SerializeToElement<IParent>(new WithOverrides(throwOnRead: true), options);
    }

    [Fact] void should_write_the_unannotated_override_as_plain_serialization_does() => polymorphic.GetProperty("name").GetString().ShouldEqual(plain.GetProperty("Name").GetString());
    [Fact] void should_omit_the_directly_excluded_override_without_calling_its_getter() => polymorphic.TryGetProperty("notWritten", out _).ShouldBeFalse();

    abstract record Base
    {
        [JsonIgnore]
        public abstract string Name { get; }

        public abstract string NotWritten { get; }
    }

    [DerivedType("parent")]
    record WithOverrides : Base, IParent
    {
        readonly bool _throwOnRead;

        public WithOverrides(bool throwOnRead) => _throwOnRead = throwOnRead;

        public override string Name => "visible";

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWriting)]
        public override string NotWritten => _throwOnRead ? throw new InvalidOperationException() : "ignored";
    }
}
