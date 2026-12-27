// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Frozen;
using System.Globalization;
using System.Numerics;

namespace Cratis.Concepts;

/// <summary>
/// Represents the text form of the values concepts hold. It is always culture invariant, so that text written in one culture reads back as the same value in another.
/// </summary>
internal static class ConceptValueText
{
    /// <summary>
    /// The value types that <see cref="Types.TypeConversion"/> cannot read from text.
    /// </summary>
    static readonly FrozenDictionary<Type, Func<string, object>> _parsers = new Dictionary<Type, Func<string, object>>
    {
        [typeof(nint)] = Parse<nint>,
        [typeof(nuint)] = Parse<nuint>,
        [typeof(Int128)] = Parse<Int128>,
        [typeof(UInt128)] = Parse<UInt128>,
        [typeof(BigInteger)] = Parse<BigInteger>,
        [typeof(Half)] = Parse<Half>,
        [typeof(Version)] = Version.Parse
    }.ToFrozenDictionary();

    /// <summary>
    /// Write a value as text.
    /// </summary>
    /// <param name="value">Value to write.</param>
    /// <returns>The text, which holds the full precision of the value.</returns>
    internal static string? Write(object? value) => value switch
    {
        null => null,
        string text => text,
        Enum => value.ToString(),
        DateTime or DateTimeOffset or DateOnly or TimeOnly => ((IFormattable)value).ToString("o", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()
    };

    /// <summary>
    /// Read text as a value of a type that <see cref="Types.TypeConversion"/> cannot read from text.
    /// </summary>
    /// <param name="type">Type of value to read.</param>
    /// <param name="text">Text to read.</param>
    /// <returns>The value, or the text itself for all other types.</returns>
    internal static object Read(Type type, string text)
    {
        if (type.IsEnum)
        {
            return Enum.Parse(type, text);
        }

        return _parsers.TryGetValue(type, out var parse) ? parse(text) : text;
    }

    static object Parse<T>(string text)
        where T : IParsable<T> => T.Parse(text, CultureInfo.InvariantCulture);
}
