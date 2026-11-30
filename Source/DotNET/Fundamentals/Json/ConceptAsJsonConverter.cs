// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Concepts;

namespace Cratis.Json;

/// <summary>
/// Represents a <see cref="JsonConverter{T}"/> for <see cref="ConceptAs{T}"/>.
/// </summary>
/// <typeparam name="T">Underlying concept type.</typeparam>
public class ConceptAsJsonConverter<T> : JsonConverter<T>
{
    static readonly Type _conceptValueType = typeof(T).GetConceptValueType();

    /// <inheritdoc/>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Structured values use well-known concept value types whose members are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Structured values use well-known concept value types that are safe for AOT.")]
    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        object? value;
        var conceptValueType = _conceptValueType;

        switch (reader.TokenType)
        {
            case JsonTokenType.True:
            case JsonTokenType.False:
                value = reader.GetBoolean();
                break;

            case JsonTokenType.Number:
                value = ReadNumber(ref reader, conceptValueType);
                break;

            case JsonTokenType.StartObject:
            case JsonTokenType.StartArray:
                value = JsonSerializer.Deserialize(ref reader, conceptValueType, options);
                break;

            default:
                value = reader.GetString();
                if (conceptValueType.IsEnum)
                {
                    value = Enum.Parse(conceptValueType, (value as string)!);
                }
                break;
        }

        if (value is null)
        {
            return default!;
        }

        return (T)ConceptFactory.CreateConceptInstance(typeToConvert, value)!;
    }

    /// <inheritdoc/>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Concept JSON serialization uses well-known concept types whose members are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Concept JSON serialization uses well-known concept types that are safe for AOT.")]
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        if (value is null) return;

        var actualValue = value is IConceptValueAccessor accessor ? accessor.ValueAsObject : value.GetConceptValue();
        if (actualValue is null) return;

        var conceptValueType = _conceptValueType;
        if (conceptValueType == typeof(DateOnly))
        {
            writer.WriteStringValue(((DateOnly)actualValue).ToString("O"));
        }
        else if (conceptValueType == typeof(TimeOnly))
        {
            writer.WriteStringValue(((TimeOnly)actualValue).ToString("O"));
        }
        else if (conceptValueType == typeof(byte))
        {
            writer.WriteNumberValue((byte)actualValue);
        }
        else if (conceptValueType == typeof(sbyte))
        {
            writer.WriteNumberValue((sbyte)actualValue);
        }
        else if (conceptValueType == typeof(short))
        {
            writer.WriteNumberValue((short)actualValue);
        }
        else if (conceptValueType == typeof(ushort))
        {
            writer.WriteNumberValue((ushort)actualValue);
        }
        else if (conceptValueType == typeof(int))
        {
            writer.WriteNumberValue((int)actualValue);
        }
        else if (conceptValueType == typeof(uint))
        {
            writer.WriteNumberValue((uint)actualValue);
        }
        else if (conceptValueType == typeof(long))
        {
            writer.WriteNumberValue((long)actualValue);
        }
        else if (conceptValueType == typeof(ulong))
        {
            writer.WriteNumberValue((ulong)actualValue);
        }
        else if (conceptValueType == typeof(float))
        {
            writer.WriteNumberValue((float)actualValue);
        }
        else if (conceptValueType == typeof(double))
        {
            writer.WriteNumberValue((double)actualValue);
        }
        else if (conceptValueType == typeof(decimal))
        {
            writer.WriteNumberValue((decimal)actualValue);
        }
        else if (conceptValueType == typeof(bool))
        {
            writer.WriteBooleanValue((bool)actualValue);
        }
        else if (conceptValueType == typeof(Guid))
        {
            writer.WriteStringValue((Guid)actualValue);
        }
        else if (conceptValueType.IsEnum)
        {
            EnumJson.WriteEnum(writer, actualValue, conceptValueType);
        }
        else
        {
            var rawValue = JsonSerializer.Serialize(actualValue, conceptValueType, options);
            writer.WriteRawValue(rawValue);
        }
    }

    static object ReadNumber(ref Utf8JsonReader reader, Type conceptValueType)
    {
        if (conceptValueType == typeof(byte))
        {
            return reader.GetByte();
        }

        if (conceptValueType == typeof(sbyte))
        {
            return reader.GetSByte();
        }

        if (conceptValueType == typeof(short))
        {
            return reader.GetInt16();
        }

        if (conceptValueType == typeof(ushort))
        {
            return reader.GetUInt16();
        }

        if (conceptValueType == typeof(int))
        {
            return reader.GetInt32();
        }

        if (conceptValueType == typeof(uint))
        {
            return reader.GetUInt32();
        }

        if (conceptValueType == typeof(long))
        {
            return reader.GetInt64();
        }

        if (conceptValueType == typeof(ulong))
        {
            return reader.GetUInt64();
        }

        if (conceptValueType == typeof(float))
        {
            return (float)reader.GetDouble();
        }

        if (conceptValueType == typeof(double))
        {
            return reader.GetDouble();
        }

        if (conceptValueType == typeof(decimal))
        {
            return reader.GetDecimal();
        }

        if (conceptValueType == typeof(bool))
        {
            return reader.GetBoolean();
        }

        if (conceptValueType == typeof(Guid))
        {
            return reader.GetGuid();
        }

        if (conceptValueType.IsEnum)
        {
            return EnumJson.ReadEnum(ref reader, conceptValueType);
        }

        throw new UnsupportedConceptValueType(conceptValueType);
    }
}
