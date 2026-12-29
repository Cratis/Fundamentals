// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Concepts;
using Cratis.Json;
using Cratis.Reflection;

namespace Cratis.Types;

/// <summary>
/// Helper methods for type conversion.
/// </summary>
public static class TypeConversion
{
    static readonly object _noConversion = new();
    static readonly MethodInfo _getValueMethod = typeof(JsonValue).GetMethod(nameof(JsonValue.GetValue))!;

    /// <summary>
    /// The known conversions. Convert returns <see cref="_noConversion"/> when the value cannot be read as the type; Fallback is what the public Convert method then uses.
    /// </summary>
    static readonly (Func<Type, bool> Matches, Func<object, Type, object> Convert, Func<object, object> Fallback)[] _knownConversions =
    [
        (_ => _.IsGuid(), ConvertToGuid, _ => Guid.Empty),
        (_ => _.IsString(), (value, _) => value, _ => _noConversion),
        (_ => _.IsDate(), (value, _) => ConvertToDateTime(value), value => value is string ? _noConversion : default(DateTime)),
        (_ => _.IsDateOnly(), (value, _) => ConvertParsed<DateOnly>(value, (s, out r) => DateOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out r)), _ => default(DateOnly)),
        (_ => _.IsTimeOnly(), (value, _) => ConvertParsed<TimeOnly>(value, (s, out r) => TimeOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out r)), _ => default(TimeOnly)),
        (_ => _.IsDateTimeOffset(), (value, _) => ConvertParsed<DateTimeOffset>(value, (s, out r) => DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out r)), _ => default(DateTimeOffset)),
        (_ => _.IsTimeSpan(), (value, _) => ConvertParsed<TimeSpan>(value, (s, out r) => TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out r)), _ => default(TimeSpan)),
        (_ => _ == typeof(byte[]), (value, _) => ConvertToByteArray(value), _ => Array.Empty<byte>()),
    ];

    delegate bool TryParser<T>(string? text, out T result);

    /// <summary>
    /// Convert a value to specified type.
    /// </summary>
    /// <param name="type">Type to convert to.</param>
    /// <param name="value">Input value.</param>
    /// <returns>Converted instance.</returns>
    /// <remarks>
    /// Text that cannot be read as a <see cref="DateOnly"/>, <see cref="TimeOnly"/>, <see cref="DateTimeOffset"/> or <see cref="TimeSpan"/>
    /// gives the default value of that type. Use <see cref="TryConvert"/> to tell a failed conversion from a real value.
    /// </remarks>
    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    public static object Convert([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type, object value)
    {
        if (value is null)
        {
            return value!;
        }

        if (TryConvertDirectly(type, ref value, out var converted))
        {
            return converted;
        }

        converted = ConvertToKnownType(type, value);
        if (ReferenceEquals(converted, _noConversion))
        {
            converted = GetFallback(type, value);
        }

        return CoerceToType(type, converted);
    }

    /// <summary>
    /// Try to convert a value to a specified type.
    /// </summary>
    /// <param name="type">Type to convert to. For a nullable value type, the value is converted to the underlying type.</param>
    /// <param name="value">Input value.</param>
    /// <param name="result">Converted instance, or null when the value could not be converted.</param>
    /// <returns>True if the value was converted, false if not.</returns>
    /// <remarks>
    /// Unlike <see cref="Convert"/>, this does not give a default value in place of a value that cannot be converted.
    /// For a JSON object or array, this covers the value as a whole; its members are read by the JSON converters.
    /// A null value is converted to null when the type accepts null.
    /// </remarks>
    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    public static bool TryConvert(Type type, object? value, out object? result)
    {
        result = null;
        var underlyingType = Nullable.GetUnderlyingType(type);
        var targetType = underlyingType ?? type;

        if (value is not null && value.GetType() != targetType && value.IsConcept())
        {
            value = value.GetConceptValue();
        }

        if (value is null or JsonElement { ValueKind: JsonValueKind.Null })
        {
            return !type.IsValueType || underlyingType is not null;
        }

        if (value.GetType() == targetType)
        {
            result = value;
            return true;
        }

        try
        {
            return TryConvertValue(targetType, value, out result);
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException or ArgumentException)
        {
            return false;
        }
    }

    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    static bool TryConvertValue(Type type, object value, out object? result)
    {
        result = null;

        // The JSON converter for concepts uses Convert, which can give a default value. Check the value it reads first.
        if (value is JsonElement jsonElement && type.IsConcept() && !CanConvertForConcept(jsonElement, type.GetConceptValueType()))
        {
            return false;
        }

        if (TryConvertDirectly(type, ref value, out var converted))
        {
            result = converted;
            return true;
        }

        converted = ConvertToKnownType(type, value);
        if (ReferenceEquals(converted, _noConversion))
        {
            return false;
        }

        result = CoerceToType(type, converted);
        return true;
    }

    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    static bool CanConvertForConcept(JsonElement jsonElement, Type conceptValueType)
    {
        // The same input that the JSON converter gives to Convert. Null means that the converter reads the value type itself and refuses what does not fit.
        object? input = jsonElement.ValueKind switch
        {
            JsonValueKind.String when !conceptValueType.IsEnum => jsonElement.GetString(),
            JsonValueKind.True or JsonValueKind.False => jsonElement.GetBoolean(),
            _ => null
        };

        return input is null || TryConvert(conceptValueType, input, out _);
    }

    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    static bool TryConvertDirectly(Type type, ref object value, out object result)
    {
        // Fast path: already the requested type and not something that needs unwrapping.
        if (IsAlreadyRequestedType(value.GetType(), type))
        {
            result = value;
            return true;
        }

        if (TryConvertJson(ref value, type, out result))
        {
            return true;
        }

        if (value.IsConcept())
        {
            value = value.GetConceptValue();
        }

        result = value;
        return value.GetType() == type;
    }

    static object CoerceToType(Type type, object? val)
    {
        if (val is null || !NeedsCoercion(type, val))
        {
            return val!;
        }

        return type == typeof(string) ? val.ToString()! : System.Convert.ChangeType(val, type, CultureInfo.InvariantCulture);
    }

    static bool NeedsCoercion(Type type, object val) =>
        val.GetType() != type && !IsGuidFromString(type, val);

    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    static bool TryConvertJson(ref object value, Type type, out object result)
    {
        result = null!;
        if (value is JsonElement jsonElement)
        {
            if (TryDeserialize(jsonElement, type, out result))
            {
                return true;
            }

            value = jsonElement.ToString();
        }

        return value is JsonValue && TryGetJsonValue(value, type, out result);
    }

    static bool IsAlreadyRequestedType(Type runtimeType, Type type) =>
        runtimeType == type && (runtimeType == typeof(string) || (runtimeType.IsValueType && runtimeType != typeof(JsonElement)));

    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Deserializes JSON elements to the target type at runtime.")]
    static bool TryDeserialize(JsonElement jsonElement, Type type, out object result)
    {
        try
        {
            result = jsonElement.Deserialize(type, Globals.JsonSerializerOptions)!;
            return true;
        }
        catch
        {
            result = null!;
            return false;
        }
    }

    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    [RequiresUnreferencedCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    static bool TryGetJsonValue(object value, Type type, out object result)
    {
        try
        {
            result = _getValueMethod.MakeGenericMethod(type).Invoke(value, [])!;
            return true;
        }
        catch
        {
            try
            {
                result = System.Convert.ChangeType(value.ToString(), type, CultureInfo.InvariantCulture)!;
                return true;
            }
            catch
            {
                result = null!;
                return false;
            }
        }
    }

    static object ConvertToKnownType(Type type, object value)
    {
        foreach (var (matches, convert, _) in _knownConversions)
        {
            if (matches(type))
            {
                return convert(value, value.GetType());
            }
        }

        return type.IsAPrimitiveType() ? value : _noConversion;
    }

    static object GetFallback(Type type, object value)
    {
        foreach (var (matches, _, fallback) in _knownConversions)
        {
            if (matches(type))
            {
                return fallback(value);
            }
        }

        return _noConversion;
    }

    static object ConvertToGuid(object value, Type valueType)
    {
        if (valueType.IsGuid()) return value;
        if (valueType.IsString()) return Guid.Parse(value.ToString()!);
        return valueType == typeof(byte[]) ? new Guid((value as byte[])!) : _noConversion;
    }

    static object ConvertToDateTime(object value) => value switch
    {
        DateTime => value,
        string text => ParseDateTime(text),
        _ => _noConversion
    };

    static object ParseDateTime(string text)
    {
        if (text.Contains('+') && DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var assumedUniversal))
        {
            return assumedUniversal;
        }

        if (text.EndsWith('Z') && DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var adjustedToUniversal))
        {
            return adjustedToUniversal;
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var assumedLocal) ? assumedLocal : _noConversion;
    }

    static object ConvertParsed<T>(object value, TryParser<T> tryParse)
        where T : struct
    {
        if (value is T) return value;
        return tryParse(value.ToString(), out var parsed) ? parsed : _noConversion;
    }

    static object ConvertToByteArray(object value) => value switch
    {
        byte[] bytes => bytes,
        string base64 => System.Convert.FromBase64String(base64),
        IEnumerable<object> boxedBytes => (byte[])[.. boxedBytes.Select(System.Convert.ToByte)],
        _ => _noConversion
    };

    static bool IsGuidFromString(Type genericArgumentType, object value)
    {
        return genericArgumentType == typeof(Guid) && value.GetType() == typeof(string);
    }
}
