// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.Numerics;

namespace Cratis.Concepts.for_ConceptAsTypeConverter;

public class when_converting_through_text : Specification
{
    public static TheoryData<Type, object, string> Values => new()
    {
        { typeof(TextConcept), "some text", "some text" },
        { typeof(TextConcept), string.Empty, string.Empty },
        { typeof(BooleanConcept), true, "True" },
        { typeof(BooleanConcept), false, "False" },
        { typeof(CharacterConcept), 'x', "x" },
        { typeof(SignedByteConcept), sbyte.MinValue, "-128" },
        { typeof(ByteConcept), byte.MaxValue, "255" },
        { typeof(ShortConcept), short.MinValue, "-32768" },
        { typeof(UnsignedShortConcept), ushort.MaxValue, "65535" },
        { typeof(IntegerConcept), int.MinValue, "-2147483648" },
        { typeof(IntegerConcept), 0, "0" },
        { typeof(UnsignedIntegerConcept), uint.MaxValue, "4294967295" },
        { typeof(LongConcept), long.MinValue, "-9223372036854775808" },
        { typeof(UnsignedLongConcept), 0UL, "0" },
        { typeof(UnsignedLongConcept), ulong.MaxValue, "18446744073709551615" },
        { typeof(NativeIntegerConcept), (nint)(-42), "-42" },
        { typeof(UnsignedNativeIntegerConcept), (nuint)42, "42" },
        { typeof(Integer128Concept), Int128.MinValue, "-170141183460469231731687303715884105728" },
        { typeof(UnsignedInteger128Concept), UInt128.MaxValue, "340282366920938463463374607431768211455" },
        { typeof(BigIntegerConcept), BigInteger.Pow(2, 200), "1606938044258990275541962092341162602522202993782792835301376" },
        { typeof(HalfConcept), (Half)(-1.5), "-1.5" },
        { typeof(FloatConcept), -0.1f, "-0.1" },
        { typeof(FloatConcept), float.MaxValue, "3.4028235E+38" },
        { typeof(DoubleConcept), -0.1d, "-0.1" },
        { typeof(DoubleConcept), double.MaxValue, "1.7976931348623157E+308" },
        { typeof(DecimalConcept), -1234.50m, "-1234.50" },
        { typeof(DecimalConcept), decimal.MaxValue, "79228162514264337593543950335" },
        { typeof(ColorConcept), Color.Green, "Green" },
        { typeof(ColorConcept), (Color)42, "42" },
        { typeof(PermissionsConcept), Permissions.Read | Permissions.Write, "Read, Write" },
        { typeof(GuidConcept), new Guid("7e1a4d8c-0a3b-4f0e-9d0c-3f5b1c2a6e77"), "7e1a4d8c-0a3b-4f0e-9d0c-3f5b1c2a6e77" },
        { typeof(DateTimeConcept), new DateTime(2024, 6, 1, 12, 30, 45, DateTimeKind.Utc).AddTicks(1234567), "2024-06-01T12:30:45.1234567Z" },
        { typeof(DateTimeOffsetConcept), new DateTimeOffset(2024, 6, 1, 12, 30, 45, TimeSpan.FromHours(2)).AddTicks(1234567), "2024-06-01T12:30:45.1234567+02:00" },
        { typeof(DateTimeOffsetConcept), new DateTimeOffset(2024, 6, 1, 12, 30, 45, TimeSpan.FromHours(-5)), "2024-06-01T12:30:45.0000000-05:00" },
        { typeof(DateOnlyConcept), new DateOnly(2024, 6, 1), "2024-06-01" },
        { typeof(TimeOnlyConcept), new TimeOnly(12, 30, 45).Add(TimeSpan.FromTicks(1234567)), "12:30:45.1234567" },
        { typeof(TimeSpanConcept), new TimeSpan(1, 2, 3, 4, 5).Negate(), "-1.02:03:04.0050000" },
        { typeof(VersionConcept), new Version(1, 2, 3, 4), "1.2.3.4" },
    };

    [Theory]
    [MemberData(nameof(Values), DisableDiscoveryEnumeration = true)]
    void should_write_the_value_as_text(Type conceptType, object value, string text) =>
        ConverterFor(conceptType).ConvertToInvariantString(ConceptFactory.CreateConceptInstance(conceptType, value)).ShouldEqual(text);

    [Theory]
    [MemberData(nameof(Values), DisableDiscoveryEnumeration = true)]
    void should_write_the_same_text_in_any_culture(Type conceptType, object value, string text)
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NegativeSign = "~";
        culture.NumberFormat.NumberDecimalSeparator = ",";
        culture.DateTimeFormat.DateSeparator = ".";
        culture.DateTimeFormat.TimeSeparator = ".";
        var concept = ConceptFactory.CreateConceptInstance(conceptType, value);
        var currentCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = culture;
            ConverterFor(conceptType).ConvertTo(null, culture, concept, typeof(string)).ShouldEqual(text);
        }
        finally
        {
            CultureInfo.CurrentCulture = currentCulture;
        }
    }

    [Theory]
    [MemberData(nameof(Values), DisableDiscoveryEnumeration = true)]
    void should_read_the_value_back_from_the_text(Type conceptType, object value, string text) =>
        ConverterFor(conceptType).ConvertFromInvariantString(text)!.GetConceptValue().ShouldEqual(value);

    [Theory]
    [MemberData(nameof(Values), DisableDiscoveryEnumeration = true)]
    void should_write_the_same_text_after_reading_it(Type conceptType, object value, string text)
    {
        _ = value;
        var converter = ConverterFor(conceptType);
        converter.ConvertToInvariantString(converter.ConvertFromInvariantString(text)).ShouldEqual(text);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    void should_keep_the_clock_time_of_a_date_and_time_that_is_not_in_utc(DateTimeKind kind)
    {
        var value = new DateTime(2024, 6, 1, 12, 30, 45, kind);
        var converter = ConverterFor(typeof(DateTimeConcept));
        converter.ConvertFromInvariantString(converter.ConvertToInvariantString(new DateTimeConcept(value))!)!.GetConceptValue().ShouldEqual(value);
    }

    [Theory]
    [MemberData(nameof(Values), DisableDiscoveryEnumeration = true)]
    void should_still_give_the_value_itself_when_asked_for_its_type(Type conceptType, object value, string text)
    {
        _ = text;
        ConverterFor(conceptType).ConvertTo(ConceptFactory.CreateConceptInstance(conceptType, value), value.GetType()).ShouldEqual(value);
    }

    static TypeConverter ConverterFor(Type conceptType) =>
        (TypeConverter)Activator.CreateInstance(typeof(ConceptAsTypeConverter<,>).MakeGenericType(conceptType, conceptType.GetConceptValueType()))!;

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
