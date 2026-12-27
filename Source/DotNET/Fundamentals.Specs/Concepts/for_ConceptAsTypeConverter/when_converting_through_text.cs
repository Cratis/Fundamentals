// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.Numerics;

namespace Cratis.Concepts.for_ConceptAsTypeConverter;

public class when_converting_through_text : Specification
{
    static readonly Case[] _cases =
    [
        new(typeof(TextConcept), "some text", "some text"),
        new(typeof(TextConcept), string.Empty, string.Empty),
        new(typeof(BooleanConcept), true, "True"),
        new(typeof(BooleanConcept), false, "False"),
        new(typeof(CharacterConcept), 'x', "x"),
        new(typeof(SignedByteConcept), sbyte.MinValue, "-128"),
        new(typeof(ByteConcept), byte.MaxValue, "255"),
        new(typeof(ShortConcept), short.MinValue, "-32768"),
        new(typeof(UnsignedShortConcept), ushort.MaxValue, "65535"),
        new(typeof(IntegerConcept), int.MinValue, "-2147483648"),
        new(typeof(IntegerConcept), 0, "0"),
        new(typeof(UnsignedIntegerConcept), uint.MaxValue, "4294967295"),
        new(typeof(LongConcept), long.MinValue, "-9223372036854775808"),
        new(typeof(UnsignedLongConcept), 0UL, "0"),
        new(typeof(UnsignedLongConcept), ulong.MaxValue, "18446744073709551615"),
        new(typeof(NativeIntegerConcept), (nint)(-42), "-42"),
        new(typeof(UnsignedNativeIntegerConcept), (nuint)42, "42"),
        new(typeof(Integer128Concept), Int128.MinValue, "-170141183460469231731687303715884105728"),
        new(typeof(UnsignedInteger128Concept), UInt128.MaxValue, "340282366920938463463374607431768211455"),
        new(typeof(BigIntegerConcept), BigInteger.Pow(2, 200), "1606938044258990275541962092341162602522202993782792835301376"),
        new(typeof(HalfConcept), (Half)(-1.5), "-1.5"),
        new(typeof(FloatConcept), -0.1f, "-0.1"),
        new(typeof(FloatConcept), float.MaxValue, "3.4028235E+38"),
        new(typeof(DoubleConcept), -0.1d, "-0.1"),
        new(typeof(DoubleConcept), double.MaxValue, "1.7976931348623157E+308"),
        new(typeof(DoubleConcept), -0d, "-0"),
        new(typeof(DoubleConcept), double.NaN, "NaN"),
        new(typeof(DoubleConcept), double.NegativeInfinity, "-Infinity"),
        new(typeof(DecimalConcept), -1234.50m, "-1234.50"),
        new(typeof(DecimalConcept), decimal.MaxValue, "79228162514264337593543950335"),
        new(typeof(ColorConcept), Color.Green, "Green"),
        new(typeof(ColorConcept), (Color)42, "42"),
        new(typeof(PermissionsConcept), Permissions.Read | Permissions.Write, "Read, Write"),
        new(typeof(GuidConcept), new Guid("7e1a4d8c-0a3b-4f0e-9d0c-3f5b1c2a6e77"), "7e1a4d8c-0a3b-4f0e-9d0c-3f5b1c2a6e77"),
        new(typeof(DateTimeConcept), new DateTime(2024, 6, 1, 12, 30, 45, DateTimeKind.Utc).AddTicks(1234567), "2024-06-01T12:30:45.1234567Z"),
        new(typeof(DateTimeOffsetConcept), new DateTimeOffset(2024, 6, 1, 12, 30, 45, TimeSpan.FromHours(2)).AddTicks(1234567), "2024-06-01 12:30:45.1234567+02:00"),
        new(typeof(DateTimeOffsetConcept), new DateTimeOffset(2024, 6, 1, 12, 30, 45, TimeSpan.FromHours(-5)), "2024-06-01 12:30:45.0000000-05:00"),
        new(typeof(DateOnlyConcept), new DateOnly(2024, 6, 1), "2024-06-01"),
        new(typeof(TimeOnlyConcept), new TimeOnly(12, 30, 45).Add(TimeSpan.FromTicks(1234567)), "12:30:45.1234567"),
        new(typeof(TimeSpanConcept), new TimeSpan(1, 2, 3, 4, 5).Negate(), "-1.02:03:04.0050000"),
        new(typeof(VersionConcept), new Version(1, 2, 3, 4), "1.2.3.4"),
    ];

    readonly Dictionary<string, Outcome> _outcomes = [];

    public static TheoryData<string> Names => new(_cases.Select(_ => _.Name));

    void Because()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NegativeSign = "~";
        culture.NumberFormat.NumberDecimalSeparator = ",";
        culture.DateTimeFormat.DateSeparator = ".";
        culture.DateTimeFormat.TimeSeparator = ".";
        var currentCulture = CultureInfo.CurrentCulture;

        try
        {
            foreach (var testCase in _cases)
            {
                CultureInfo.CurrentCulture = currentCulture;
                var converter = ConverterFor(testCase.ConceptType);
                var concept = ConceptFactory.CreateConceptInstance(testCase.ConceptType, testCase.Value);
                var text = converter.ConvertTo(null, CultureInfo.InvariantCulture, concept, typeof(string));
                var raw = converter.ConvertTo(concept, testCase.Value.GetType());

                CultureInfo.CurrentCulture = culture;
                var textInOtherCulture = converter.ConvertTo(null, culture, concept, typeof(string));
                var read = converter.ConvertFrom(null, culture, testCase.Text)!;
                _outcomes[testCase.Name] = new(text, textInOtherCulture, raw, read.GetConceptValue(), converter.ConvertTo(read, typeof(string)));
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = currentCulture;
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    void should_write_the_value_as_text(string name) => _outcomes[name].Text.ShouldEqual(CaseFor(name).Text);

    [Theory]
    [MemberData(nameof(Names))]
    void should_write_the_same_text_in_another_culture(string name) => _outcomes[name].TextInOtherCulture.ShouldEqual(CaseFor(name).Text);

    [Theory]
    [MemberData(nameof(Names))]
    void should_read_the_value_back_from_the_text(string name) => _outcomes[name].Read.ShouldEqual(CaseFor(name).Value);

    [Theory]
    [MemberData(nameof(Names))]
    void should_write_the_same_text_after_reading_it(string name) => _outcomes[name].TextAfterReading.ShouldEqual(CaseFor(name).Text);

    [Theory]
    [MemberData(nameof(Names))]
    void should_still_give_the_value_itself_when_asked_for_its_type(string name) => _outcomes[name].Raw.ShouldEqual(CaseFor(name).Value);

    static Case CaseFor(string name) => _cases.Single(_ => _.Name == name);

    static TypeConverter ConverterFor(Type conceptType) =>
        (TypeConverter)Activator.CreateInstance(typeof(ConceptAsTypeConverter<,>).MakeGenericType(conceptType, conceptType.GetConceptValueType()))!;

    record Case(Type ConceptType, object Value, string Text)
    {
        public string Name => $"{ConceptType.Name}: '{Text}'";
    }

    record Outcome(object Text, object TextInOtherCulture, object Raw, object Read, object TextAfterReading);

    enum Color
    {
        Red = 0,
        Green = 1
    }

    [Flags]
    enum Permissions
    {
        None = 0,
        Read = 1,
        Write = 2
    }

    record TextConcept(string Value) : ConceptAs<string>(Value);
    record BooleanConcept(bool Value) : ConceptAs<bool>(Value);
    record CharacterConcept(char Value) : ConceptAs<char>(Value);
    record SignedByteConcept(sbyte Value) : ConceptAs<sbyte>(Value);
    record ByteConcept(byte Value) : ConceptAs<byte>(Value);
    record ShortConcept(short Value) : ConceptAs<short>(Value);
    record UnsignedShortConcept(ushort Value) : ConceptAs<ushort>(Value);
    record IntegerConcept(int Value) : ConceptAs<int>(Value);
    record UnsignedIntegerConcept(uint Value) : ConceptAs<uint>(Value);
    record LongConcept(long Value) : ConceptAs<long>(Value);
    record UnsignedLongConcept(ulong Value) : ConceptAs<ulong>(Value);
    record NativeIntegerConcept(nint Value) : ConceptAs<nint>(Value);
    record UnsignedNativeIntegerConcept(nuint Value) : ConceptAs<nuint>(Value);
    record Integer128Concept(Int128 Value) : ConceptAs<Int128>(Value);
    record UnsignedInteger128Concept(UInt128 Value) : ConceptAs<UInt128>(Value);
    record BigIntegerConcept(BigInteger Value) : ConceptAs<BigInteger>(Value);
    record HalfConcept(Half Value) : ConceptAs<Half>(Value);
    record FloatConcept(float Value) : ConceptAs<float>(Value);
    record DoubleConcept(double Value) : ConceptAs<double>(Value);
    record DecimalConcept(decimal Value) : ConceptAs<decimal>(Value);
    record ColorConcept(Color Value) : ConceptAs<Color>(Value);
    record PermissionsConcept(Permissions Value) : ConceptAs<Permissions>(Value);
    record GuidConcept(Guid Value) : ConceptAs<Guid>(Value);
    record DateTimeConcept(DateTime Value) : ConceptAs<DateTime>(Value);
    record DateTimeOffsetConcept(DateTimeOffset Value) : ConceptAs<DateTimeOffset>(Value);
    record DateOnlyConcept(DateOnly Value) : ConceptAs<DateOnly>(Value);
    record TimeOnlyConcept(TimeOnly Value) : ConceptAs<TimeOnly>(Value);
    record TimeSpanConcept(TimeSpan Value) : ConceptAs<TimeSpan>(Value);
    record VersionConcept(Version Value) : ConceptAs<Version>(Value);
}
