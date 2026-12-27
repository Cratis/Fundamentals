// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.ComponentModel;
using Newtonsoft.Json;

namespace Cratis.Concepts.for_ConceptAsTypeConverter;

public class when_serializing_with_newtonsoft_json : Specification
{
    Holder _holder;
    Holder _result;

    void Establish() => _holder = new(
        new("some text"),
        new(ulong.MaxValue),
        new(Guid.Parse("7e1a4d8c-0a3b-4f0e-9d0c-3f5b1c2a6e77")),
        new(true),
        new(DayOfWeek.Friday),
        new(new DateTime(2024, 6, 1, 12, 30, 45, DateTimeKind.Utc).AddTicks(1234567)),
        new(new DateTimeOffset(2024, 6, 1, 12, 30, 45, TimeSpan.FromMinutes(330)).AddTicks(1234567)));

    void Because() => _result = JsonConvert.DeserializeObject<Holder>(JsonConvert.SerializeObject(_holder))!;

    [Fact] void should_read_back_the_same_values() => _result.ShouldEqual(_holder);
    [Fact] void should_keep_the_offset() => _result.MomentWithOffset.Value.Offset.ShouldEqual(TimeSpan.FromMinutes(330));

    public record Holder(Text Text, Number Number, Identity Identity, Flag Flag, Day Day, Moment Moment, MomentWithOffset MomentWithOffset);

    [TypeConverter(typeof(ConceptAsTypeConverter<Text, string>))]
    public record Text(string Value) : ConceptAs<string>(Value);

    [TypeConverter(typeof(ConceptAsTypeConverter<Number, ulong>))]
    public record Number(ulong Value) : ConceptAs<ulong>(Value);

    [TypeConverter(typeof(ConceptAsTypeConverter<Identity, Guid>))]
    public record Identity(Guid Value) : ConceptAs<Guid>(Value);

    [TypeConverter(typeof(ConceptAsTypeConverter<Flag, bool>))]
    public record Flag(bool Value) : ConceptAs<bool>(Value);

    [TypeConverter(typeof(ConceptAsTypeConverter<Day, DayOfWeek>))]
    public record Day(DayOfWeek Value) : ConceptAs<DayOfWeek>(Value);

    [TypeConverter(typeof(ConceptAsTypeConverter<Moment, DateTime>))]
    public record Moment(DateTime Value) : ConceptAs<DateTime>(Value);

    [TypeConverter(typeof(ConceptAsTypeConverter<MomentWithOffset, DateTimeOffset>))]
    public record MomentWithOffset(DateTimeOffset Value) : ConceptAs<DateTimeOffset>(Value);
}
