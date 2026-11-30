// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Cratis.Serialization;

/// <summary>
/// Represents a <see cref="JsonConverterFactory"/> for creating converters for types that are adorned with <see cref="DerivedTypeAttribute"/>.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="DerivedTypeJsonConverterFactory"/> class.
/// </remarks>
/// <param name="derivedTypes"><see cref="IDerivedTypes"/> to use for discovering correct type.</param>
public class DerivedTypeJsonConverterFactory(IDerivedTypes derivedTypes) : JsonConverterFactory
{
    readonly IDerivedTypes _derivedTypes = derivedTypes;

    /// <inheritdoc/>
    public override bool CanConvert(Type typeToConvert) => _derivedTypes.HasDerivatives(typeToConvert);

    /// <inheritdoc/>
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Uses MakeGenericType on DerivedTypeJsonConverter<T> which is registered at startup.")]
    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        Activator.CreateInstance(typeof(DerivedTypeJsonConverter<>).MakeGenericType(typeToConvert), _derivedTypes) as JsonConverter;

    /// <summary>
    /// Gets the JSON contract for a resolved concrete type without applying the derived type converter to its root.
    /// </summary>
    /// <param name="type">The resolved concrete type.</param>
    /// <param name="options">The serializer options used for the root and its members.</param>
    /// <returns>The concrete JSON contract.</returns>
    /// <exception cref="NotSupportedException">The resolved type still has a derived type converter after removing the factory.</exception>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Concrete contracts use derived types registered at startup and preserved by the caller.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Concrete contracts use derived types registered at startup that are safe for AOT.")]
    internal static JsonTypeInfo GetConcreteTypeInfo(Type type, JsonSerializerOptions options)
    {
        if (options.TypeInfoResolver is null)
        {
            options.MakeReadOnly(populateMissingResolver: true);
        }

        var typeInfo = options.GetTypeInfo(type);
        if (!IsDerivedTypeConverter(typeInfo.Converter))
        {
            return typeInfo;
        }

        var rootOptions = new JsonSerializerOptions(options);
        rootOptions.Converters.Clear();
        foreach (var converter in options.Converters.Where(_ => _ is not DerivedTypeJsonConverterFactory && !IsDerivedTypeConverter(_)))
        {
            rootOptions.Converters.Add(converter);
        }

        // Resolve just the root with the family converter disabled. Its members resolve their
        // contracts later, after the original converters have been restored to the copied options.
        var rootTypeInfo = rootOptions.GetTypeInfo(type);
        rootOptions.Converters.Clear();
        foreach (var converter in options.Converters)
        {
            rootOptions.Converters.Add(converter);
        }

        if (IsDerivedTypeConverter(rootTypeInfo.Converter))
        {
            throw new NotSupportedException($"No concrete JSON contract is available for '{type}'.");
        }

        return rootTypeInfo;
    }

    static bool IsDerivedTypeConverter(JsonConverter converter) =>
        converter.GetType().IsGenericType && converter.GetType().GetGenericTypeDefinition() == typeof(DerivedTypeJsonConverter<>);
}
