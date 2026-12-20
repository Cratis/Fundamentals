// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using Cratis.Concepts;

namespace Cratis.Json;

/// <summary>
/// Represents extension methods for <see cref="JsonNode"/>.
/// </summary>
public static class JsonValueExtensions
{
    /// <summary>
    /// The value for midday.
    /// </summary>
    public static readonly TimeOnly Noon = new(12, 0, 0);

    static readonly Dictionary<Type, Func<object, JsonValue?>> _jsonValueCreators = CreateJsonValueCreators();

    static readonly Dictionary<Type, Func<JsonValue, Type, object>> _specialReaders = new()
    {
        [typeof(Guid)] = (v, sourceType) => sourceType == typeof(string) ? Guid.Parse(v.GetValue<string>()) : v.GetValue<Guid>(),
        [typeof(DateTimeOffset)] = ToDateTimeOffset,
        [typeof(DateOnly)] = (v, sourceType) => sourceType == typeof(DateTime)
            ? DateOnly.FromDateTime(v.GetValue<DateTime>())
            : DateOnly.Parse(v.GetValue<string>()),
        [typeof(TimeOnly)] = (v, sourceType) => sourceType == typeof(DateTime)
            ? TimeOnly.FromDateTime(v.GetValue<DateTime>())
            : TimeOnly.Parse(v.GetValue<string>()),
        [typeof(TimeSpan)] = (v, _) => TimeSpan.Parse(v.GetValue<string>()),
        [typeof(byte[])] = (v, _) => Convert.FromBase64String(v.GetValue<string>())
    };

    static readonly Dictionary<TypeCode, Func<JsonValue, Type, object>> _primitiveReaders = new()
    {
        [TypeCode.Int16] = (v, _) => v.GetValue<short>(),
        [TypeCode.UInt16] = (v, _) => v.GetValue<ushort>(),
        [TypeCode.Int32] = (v, _) => v.GetValue<int>(),
        [TypeCode.UInt32] = (v, _) => v.GetValue<uint>(),
        [TypeCode.Int64] = (v, _) => v.GetValue<long>(),
        [TypeCode.UInt64] = (v, _) => v.GetValue<ulong>(),
        [TypeCode.Byte] = (v, _) => v.GetValue<byte>(),
        [TypeCode.Single] = (v, sourceType) => sourceType == typeof(double)
            ? Convert.ChangeType(v.GetValue<double>(), typeof(float))
            : v.GetValue<float>(),
        [TypeCode.Double] = (v, _) => v.GetValue<double>(),
        [TypeCode.Decimal] = (v, _) => v.GetValue<decimal>(),
        [TypeCode.DateTime] = (v, _) => v.GetValue<DateTime>()
    };

    /// <summary>
    /// Convert a <see cref="JsonValue"/> to a specific <see cref="Type"/>.
    /// </summary>
    /// <param name="value"><see cref="JsonValue"/> to convert.</param>
    /// <param name="targetType"><see cref="Type"/> to convert to.</param>
    /// <returns>The converted type.</returns>
    public static object? ToTargetTypeValue(this JsonValue value, Type targetType)
    {
        if (targetType is null)
        {
            return null;
        }

        var types = value.GetType().GetGenericArguments();
        var sourceType = targetType;
        if (types.Length == 1)
        {
            sourceType = types[0];
        }

        if (_primitiveReaders.TryGetValue(Type.GetTypeCode(targetType), out var reader))
        {
            return reader(value, sourceType);
        }

        return ToSpecialTargetTypeValue(value, targetType, sourceType);
    }

    /// <summary>
    /// Convert any <see cref="object"/> to a <see cref="JsonValue"/>.
    /// </summary>
    /// <param name="input">Input value.</param>
    /// <returns>Converted <see cref="JsonValue"/>.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "All JsonValue.Create<T> calls use well-known BCL types that are never trimmed.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "All JsonValue.Create<T> calls use well-known BCL types that are safe for AOT.")]
    public static JsonValue? ToJsonValue(this object? input)
    {
        if (input is null)
        {
            return null;
        }

        if (input.IsConcept())
        {
            input = input.GetConceptValue();
            if (input is null)
            {
                return null;
            }
        }

        return _jsonValueCreators.TryGetValue(input.GetType(), out var creator) ? creator(input) : null;
    }

    static object? ToSpecialTargetTypeValue(JsonValue value, Type targetType, Type sourceType) =>
        _specialReaders.TryGetValue(targetType, out var reader) ? reader(value, sourceType) : null;

    static object ToDateTimeOffset(JsonValue value, Type sourceType)
    {
        if (sourceType == typeof(DateTime))
        {
            var utc = DateTime.SpecifyKind(value.GetValue<DateTime>(), DateTimeKind.Utc);
            return (DateTimeOffset)utc;
        }

        return value.GetValue<DateTimeOffset>();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "All JsonValue.Create<T> calls use well-known BCL types that are never trimmed.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "All JsonValue.Create<T> calls use well-known BCL types that are safe for AOT.")]
    static Dictionary<Type, Func<object, JsonValue?>> CreateJsonValueCreators() => new()
    {
        [typeof(short)] = v => JsonValue.Create<short>((short)v),
        [typeof(ushort)] = v => JsonValue.Create<ushort>((ushort)v),
        [typeof(int)] = v => JsonValue.Create<int>((int)v),
        [typeof(uint)] = v => JsonValue.Create<uint>((uint)v),
        [typeof(long)] = v => JsonValue.Create<long>((long)v),
        [typeof(ulong)] = v => JsonValue.Create<ulong>((ulong)v),
        [typeof(float)] = v => JsonValue.Create<float>((float)v),
        [typeof(double)] = v => JsonValue.Create<double>((double)v),
        [typeof(decimal)] = v => JsonValue.Create<decimal>((decimal)v),
        [typeof(bool)] = v => JsonValue.Create<bool>((bool)v),
        [typeof(byte)] = v => JsonValue.Create<byte>((byte)v),
        [typeof(string)] = v => JsonValue.Create<string>((string)v),
        [typeof(TimeSpan)] = v => JsonValue.Create(((TimeSpan)v).ToString()),
        [typeof(DateTime)] = v => JsonValue.Create<DateTime>((DateTime)v),
        [typeof(DateTimeOffset)] = v => JsonValue.Create<DateTimeOffset>((DateTimeOffset)v),
        [typeof(DateOnly)] = v => JsonValue.Create<DateTime>(((DateOnly)v).ToDateTime(Noon)),
        [typeof(TimeOnly)] = v => JsonValue.Create<DateTime>(DateTime.MinValue.Add(((TimeOnly)v).ToTimeSpan())),
        [typeof(Guid)] = v => JsonValue.Create<Guid>((Guid)v),
        [typeof(byte[])] = v => JsonValue.Create(Convert.ToBase64String((byte[])v))
    };
}
