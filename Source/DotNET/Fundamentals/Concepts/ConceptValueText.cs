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
    /// The format of a <see cref="DateTimeOffset"/>, without the 'T' of ISO 8601. Newtonsoft.Json turns text with it into a <see cref="DateTime"/> before a type converter sees it, which loses the offset.
    /// </summary>
    const string DateTimeOffsetFormat = "yyyy-MM-dd HH:mm:ss.fffffffzzz";

    /// <summary>
    /// The value types, besides primitives, that <see cref="Types.TypeConversion"/> reads from text.
    /// </summary>
    static readonly FrozenSet<Type> _readTypes = new HashSet<Type>
    {
        typeof(decimal),
        typeof(Guid),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(DateOnly),
        typeof(TimeOnly),
        typeof(TimeSpan)
    }.ToFrozenSet();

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
    /// Write a value as text that holds its full precision.
    /// </summary>
    /// <param name="type">Type of value the text is read back as.</param>
    /// <param name="value">Value to write.</param>
    /// <returns>The text, or the value itself when its type cannot be read back from text.</returns>
    internal static object? Write(Type type, object? value)
    {
        if (value is null || !CanRead(type))
        {
            return value;
        }

        return value switch
        {
            DateTimeOffset dateTimeOffset => dateTimeOffset.ToString(DateTimeOffsetFormat, CultureInfo.InvariantCulture),
            DateTime or DateOnly or TimeOnly => ((IFormattable)value).ToString("o", CultureInfo.InvariantCulture),
            IFormattable formattable when !type.IsEnum => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };
    }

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

    static bool CanRead(Type type) => type.IsPrimitive || type.IsEnum || _readTypes.Contains(type) || _parsers.ContainsKey(type);

    static object Parse<T>(string text)
        where T : IParsable<T> => T.Parse(text, CultureInfo.InvariantCulture);
}
