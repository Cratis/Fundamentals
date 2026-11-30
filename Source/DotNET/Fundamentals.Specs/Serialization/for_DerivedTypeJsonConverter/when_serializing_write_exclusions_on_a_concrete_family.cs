// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cratis.Serialization.for_DerivedTypeJsonConverter;

public class when_serializing_write_exclusions_on_a_concrete_family : Specification
{
    JsonSerializerOptions options;
    JsonElement result;

    void Establish()
    {
        var derivedTypes = new Mock<IDerivedTypes>();
        derivedTypes.Setup(_ => _.HasDerivatives(typeof(ITarget))).Returns(true);
        derivedTypes.Setup(_ => _.HasDerivatives(typeof(Branch))).Returns(true);
        options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new DerivedTypeJsonConverterFactory(derivedTypes.Object));
    }

    void Because() => result = JsonSerializer.SerializeToElement<ITarget>(new Branch(), options);

    [Fact] void should_write_the_included_property() => result.GetProperty("name").GetString().ShouldEqual("visible");
    [Fact] void should_omit_the_read_only_json_property() => result.TryGetProperty("notWritten", out _).ShouldBeFalse();
    [Fact] void should_omit_the_null_property() => result.TryGetProperty("optional", out _).ShouldBeFalse();
    [Fact] void should_omit_the_default_property() => result.TryGetProperty("count", out _).ShouldBeFalse();

    interface ITarget;

    [DerivedType("write-exclusions-branch")]
    record Branch : ITarget
    {
        public string Name => "visible";

        public string Collision => "first";
        public string collision => "last";

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWriting)]
        public string NotWritten => throw new InvalidOperationException();

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Optional => null;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int Count => 0;
    }
}
