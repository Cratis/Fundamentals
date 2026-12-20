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

    static readonly (Func<Type, bool> Matches, Func<Type, object, Type, object> Convert)[] _knownConversions =
    [
        (_ => _.IsGuid(), (_, value, valueType) => ConvertToGuid(value, valueType)),
        (_ => _.IsString(), (_, value, _) => value ?? string.Empty),
        (_ => _.IsDate(), (_, value, _) => ConvertToDateTime(value)),
        (_ => _.IsDateOnly(), (_, value, _) => ConvertParsed<DateOnly>(value, (s, out r) => DateOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out r))),
        (_ => _.IsTimeOnly(), (_, value, _) => ConvertParsed<TimeOnly>(value, (s, out r) => TimeOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out r))),
        (_ => _.IsDateTimeOffset(), (_, value, _) => ConvertParsed<DateTimeOffset>(value, (s, out r) => DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out r))),
        (_ => _.IsTimeSpan(), (_, value, _) => ConvertParsed<TimeSpan>(value, (s, out r) => TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out r))),
        (_ => _ == typeof(byte[]), (_, value, _) => ConvertToByteArray(value)),
    ];

    delegate bool TryParser<T>(string? text, out T result);

    /// <summary>
    /// Convert a value to specified type.
    /// </summary>
    /// <param name="type">Type to convert to.</param>
    /// <param name="value">Input value.</param>
    /// <returns>Converted instance.</returns>
    [RequiresUnreferencedCode("Deserializes JSON elements to the target type; the type's members may be trimmed.")]
    [RequiresDynamicCode("Uses MakeGenericMethod to invoke JsonValue.GetValue<T> at runtime.")]
    public static object Convert([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type, object value)
    {
        if (value is null)
        {
            return value!;
        }

        // Fast path: already the requested type and not something that needs unwrapping.
        if (IsAlreadyRequestedType(value.GetType(), type))
        {
            return value;
        }

        if (TryConvertJson(ref value, type, out var jsonResult))
        {
            return jsonResult;
        }

        if (value.IsConcept())
        {
            value = value.GetConceptValue();
        }

        var valueType = value.GetType();
        if (valueType == type)
        {
            return value;
        }

        return CoerceToType(type, ConvertToKnownType(type, value, valueType));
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

    static object ConvertToKnownType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type type, object value, Type valueType)
    {
        foreach (var (matches, convert) in _knownConversions)
        {
            if (matches(type))
            {
                return convert(type, value, valueType);
            }
        }

        return type.IsAPrimitiveType() ? value ?? Activator.CreateInstance(type)! : _noConversion;
    }

    static object ConvertToGuid(object value, Type valueType)
    {
        if (valueType.IsGuid()) return value;
        if (valueType.IsString()) return Guid.Parse(value.ToString()!);
        return valueType == typeof(byte[]) ? new Guid((value as byte[])!) : Guid.Empty;
    }

    static object ConvertToDateTime(object value) => value switch
    {
        DateTime => value,
        string text => ParseDateTime(text),
        _ => default(DateTime)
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
        return tryParse(value.ToString(), out var parsed) ? parsed : default;
    }

    static byte[] ConvertToByteArray(object value) => value switch
    {
        byte[] bytes => bytes,
        string base64 => System.Convert.FromBase64String(base64),
        IEnumerable<object> boxedBytes => [.. boxedBytes.Select(System.Convert.ToByte)],
        _ => []
    };

    static bool IsGuidFromString(Type genericArgumentType, object value)
    {
        return genericArgumentType == typeof(Guid) && value.GetType() == typeof(string);
    }
}
