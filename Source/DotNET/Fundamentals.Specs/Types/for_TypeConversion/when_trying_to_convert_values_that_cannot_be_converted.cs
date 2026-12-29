// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Cratis.Types.for_TypeConversion;

public class when_trying_to_convert_values_that_cannot_be_converted : Specification
{
    static readonly object _anything = new();

    [Theory]
    [InlineData(typeof(DateOnly))]
    [InlineData(typeof(TimeOnly))]
    [InlineData(typeof(DateTime))]
    [InlineData(typeof(DateTimeOffset))]
    [InlineData(typeof(TimeSpan))]
    [InlineData(typeof(Guid))]
    [InlineData(typeof(int))]
    [InlineData(typeof(byte[]))]
    [InlineData(typeof(Version))]
    [InlineData(typeof(DateOnly?))]
    public void should_report_failure_for_text(Type type) => ShouldFail(type, "not a value!");

    [Theory]
    [InlineData(typeof(DateOnly))]
    [InlineData(typeof(TimeOnly))]
    [InlineData(typeof(DateTime))]
    [InlineData(typeof(DateTimeOffset))]
    [InlineData(typeof(TimeSpan))]
    [InlineData(typeof(Guid))]
    public void should_report_failure_for_json_text(Type type)
    {
        ShouldFail(type, JsonSerializer.SerializeToElement("not a value!"));
        ShouldFail(type, JsonValue.Create("not a value!"));
    }

    [Theory]
    [InlineData(typeof(DateTime))]
    [InlineData(typeof(Guid))]
    [InlineData(typeof(byte[]))]
    public void should_report_failure_for_an_unsupported_value(Type type) => ShouldFail(type, _anything);

    [Fact] void should_report_failure_for_a_number_outside_the_range_of_the_type() => ShouldFail(typeof(byte), 1000);
    [Fact] void should_report_failure_for_bytes_of_the_wrong_length_for_a_guid() => ShouldFail(typeof(Guid), new byte[] { 1, 2, 3 });
    [Fact] void should_report_failure_for_null_when_the_type_does_not_accept_null() => ShouldFail(typeof(DateOnly), null);

    static void ShouldFail(Type type, object? value)
    {
        TypeConversion.TryConvert(type, value, out var result).ShouldBeFalse();
        result.ShouldBeNull();
    }
}
