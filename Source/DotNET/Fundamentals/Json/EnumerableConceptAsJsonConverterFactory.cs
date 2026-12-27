// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Concepts;
using Cratis.Reflection;

namespace Cratis.Json;

/// <summary>
/// Represents a <see cref="JsonConverterFactory"/> for providing <see cref="EnumerableConceptAsJsonConverter{T}"/> for enumerable concept types.
/// </summary>
public class EnumerableConceptAsJsonConverterFactory : JsonConverterFactory
{
    /// <inheritdoc/>
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Dictionary interfaces are BCL types that are always preserved by the runtime.")]
    public override bool CanConvert(Type typeToConvert) =>
        !typeToConvert.IsDictionary() &&
        !IsReadOnlyDictionary(typeToConvert) &&
        !Array.Exists(typeToConvert.GetInterfaces(), IsReadOnlyDictionary) &&
        typeToConvert.IsEnumerable() &&
        typeToConvert.IsGenericType &&
        typeToConvert.GetGenericArguments()[0].IsConcept();

    /// <inheritdoc/>
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Uses MakeGenericType on EnumerableConceptAsJsonConverter<T>; concept types are always preserved.")]
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var enumerableConverterType = typeof(EnumerableConceptAsJsonConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()[0]);
        return (Activator.CreateInstance(enumerableConverterType) as JsonConverter)!;
    }

    static bool IsReadOnlyDictionary(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>);
}
