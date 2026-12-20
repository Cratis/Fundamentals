// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Cratis.Strings;

namespace Cratis.Serialization;

/// <summary>
/// Represents a <see cref="JsonConverter{T}"/> for converting types that are adorned with the <see cref="DerivedTypeAttribute"/>.
/// </summary>
/// <typeparam name="T">The interface the derived type implements to convert.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="DerivedTypeJsonConverter{T}"/> class.
/// </remarks>
/// <param name="derivedTypes"><see cref="IDerivedTypes"/> to use for discovering correct type.</param>
public class DerivedTypeJsonConverter<T>(IDerivedTypes derivedTypes) : JsonConverter<T>
{
    /// <summary>
    /// The property used in JSON to identify the derived type id.
    /// </summary>
    public const string DerivedTypeIdProperty = "_derivedTypeId";

    readonly IDerivedTypes _derivedTypes = derivedTypes;
    [SuppressMessage("Style", "IDE0028:Simplify collection initialization", Justification = "ConditionalWeakTable has no collection expression support.")]
    readonly ConditionalWeakTable<JsonSerializerOptions, ConcurrentDictionary<Type, IncludedProperty[]>> _includedProperties = new();

    /// <inheritdoc/>
    /// <remarks>
    /// A missing derived type identifier returns the default value so payloads written without nested
    /// identifiers by earlier versions remain readable when replaying persisted events.
    /// </remarks>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type JSON deserialization uses types registered at startup that are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type JSON deserialization uses types registered at startup that are safe for AOT.")]
    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var document = JsonDocument.ParseValue(ref reader);

        if (TryGetDiscriminator(document.RootElement, options, out var value))
        {
            var derivedTypeId = (DerivedTypeId)value.GetString()!;
            var derivedType = _derivedTypes.GetDerivedTypeFor(typeToConvert, derivedTypeId);
            var instance = document.Deserialize(DerivedTypeJsonConverterFactory.GetConcreteTypeInfo(derivedType, options));
            return (T)instance!;
        }
        return default!;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Nested children and collections declared with a derived type family use their declared types
    /// to preserve type identifiers and the converter's naming rules. Other properties use runtime types.
    /// </remarks>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type JSON serialization uses types registered at startup that are preserved.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Derived type JSON serialization accesses well-known type properties that are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type JSON serialization uses types registered at startup that are safe for AOT.")]
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            JsonSerializer.Serialize(writer, null!, options);
            return;
        }

        var properties = CollectProperties(value, options);

        writer.WriteStartObject();
        foreach (var property in properties)
        {
            writer.WritePropertyName(GetWritePropertyName(property.Key, options));
            JsonSerializer.Serialize(writer, property.Value.Value, property.Value.SerializationType, options);
        }
        writer.WriteEndObject();
    }

    static bool TryGetDiscriminator(JsonElement element, JsonSerializerOptions options, out JsonElement value)
    {
        if (element.TryGetProperty(DerivedTypeIdProperty, out value))
        {
            return true;
        }

        var legacyName = options.DictionaryKeyPolicy?.ConvertName(DerivedTypeIdProperty);
        return legacyName is not null && element.TryGetProperty(legacyName, out value);
    }

    static string GetWritePropertyName(string name, JsonSerializerOptions? options) =>
        name == DerivedTypeIdProperty ? name : options?.DictionaryKeyPolicy?.ConvertName(name) ?? name;

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Derived type JSON serialization accesses well-known type properties that are preserved.")]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type JSON serialization uses types registered at startup that are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type JSON serialization uses types registered at startup that are safe for AOT.")]
    static IncludedProperty[] ResolveIncludedProperties(Type type, JsonSerializerOptions? options)
    {
        options ??= JsonSerializerOptions.Default;
        var typeInfo = GetWriteTypeInfo(type, options);
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
        {
            throw new NotSupportedException($"No JSON object contract is available for '{type}'.");
        }

        if (!typeInfo.IsReadOnly)
        {
            ValidateMemberContracts(typeInfo, options);
        }

        return [.. type.GetProperties().Select(_ => CreateIncludedProperty(_, typeInfo, options)).OfType<IncludedProperty>()];
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type JSON serialization uses types registered at startup that are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type JSON serialization uses types registered at startup that are safe for AOT.")]
    static JsonTypeInfo GetWriteTypeInfo(Type type, JsonSerializerOptions options)
    {
        if (options.TypeInfoResolver is null)
        {
            options.MakeReadOnly(populateMissingResolver: true);
        }

        if (options.TypeInfoResolver is not DefaultJsonTypeInfoResolver { Modifiers.Count: 0 } resolver ||
            resolver.GetType() != typeof(DefaultJsonTypeInfoResolver))
        {
            return DerivedTypeJsonConverterFactory.GetConcreteTypeInfo(type, options);
        }

        // Probe only the root before STJ configures members or binds constructor parameters.
        var namingPolicy = options.PropertyNamingPolicy is { } configuredPolicy ? new RootWriteNamingPolicy(configuredPolicy, GetWriteMetadataNamePrefix(type)) : null;
        var writeMetadata = DerivedTypeJsonConverterFactory.GetConcreteTypeInfo(type, new JsonSerializerOptions(options)
        {
            PropertyNamingPolicy = namingPolicy,
            PropertyNameCaseInsensitive = false
        });

        return HasRootCollision(writeMetadata, options.PropertyNameCaseInsensitive, namingPolicy)
            ? writeMetadata
            : DerivedTypeJsonConverterFactory.GetConcreteTypeInfo(type, options);
    }

    static bool HasRootCollision(JsonTypeInfo typeInfo, bool ignoreCase, RootWriteNamingPolicy? namingPolicy)
    {
        var names = new HashSet<string>(ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        var parameterPositions = new HashSet<int>();
        foreach (var property in typeInfo.Properties)
        {
            var name = namingPolicy?.GetConfiguredName(property.Name) ?? property.Name;
            if (!names.Add(name) || RepeatsParameterPosition(property, parameterPositions))
            {
                return true;
            }
        }

        return false;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type members use serializer contracts for types preserved by the caller.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type members use serializer contracts supported by the caller.")]
    static void ValidateMemberContracts(JsonTypeInfo typeInfo, JsonSerializerOptions options)
    {
        // Mutable root metadata does not configure its members. Resolve them using the caller's
        // options; selecting a runtime type for output must not bypass a failing member contract.
        foreach (var member in typeInfo.Properties.Where(_ => _.Get is not null || _.Set is not null))
        {
            _ = options.GetTypeInfo(member.PropertyType);
            if (member.CustomConverter is JsonConverterFactory factory)
            {
                _ = factory.CreateConverter(member.PropertyType, options);
            }
        }
    }

    static IncludedProperty? CreateIncludedProperty(PropertyInfo property, JsonTypeInfo typeInfo, JsonSerializerOptions options)
    {
        var ignoreAttribute = property.GetCustomAttribute<JsonIgnoreAttribute>(inherit: false);
        if (ignoreAttribute?.Condition is JsonIgnoreCondition.Always or JsonIgnoreCondition.WhenWriting)
        {
            return null;
        }

        var jsonProperty = typeInfo.Properties.FirstOrDefault(_ => _.AttributeProvider is PropertyInfo info && info.Name == property.Name && info.DeclaringType == property.DeclaringType);
        if (jsonProperty?.Get is null)
        {
            return null;
        }

        if (IgnoredAsReadOnly(jsonProperty, ignoreAttribute, options))
        {
            return null;
        }

        return new IncludedProperty(property, jsonProperty.Get, jsonProperty.ShouldSerialize, ignoreAttribute?.Condition ?? options.DefaultIgnoreCondition);
    }

    static bool RepeatsParameterPosition(JsonPropertyInfo property, HashSet<int> parameterPositions) =>
        property.AssociatedParameter is { } parameter && !parameterPositions.Add(parameter.Position);

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type members use serializer contracts for types preserved by the caller.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type members use serializer contracts supported by the caller.")]
    static bool IgnoredAsReadOnly(JsonPropertyInfo property, JsonIgnoreAttribute? ignoreAttribute, JsonSerializerOptions options)
    {
        if (!ReadOnlyIgnoreApplies(property, ignoreAttribute, options))
        {
            return false;
        }

        return options.GetTypeInfo(property.PropertyType).Kind is not (JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary);
    }

    static bool ReadOnlyIgnoreApplies(JsonPropertyInfo property, JsonIgnoreAttribute? ignoreAttribute, JsonSerializerOptions options) =>
        options.IgnoreReadOnlyProperties && property.Set is null && ignoreAttribute?.Condition != JsonIgnoreCondition.Never;

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Derived type JSON serialization accesses members of registered types that are preserved.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Derived type JSON serialization accesses members of registered base types that are preserved.")]
    static string GetWriteMetadataNamePrefix(Type type)
    {
        // Keep projected CLR names in a separate namespace from explicit JSON aliases.
        var prefixLength = 1;
        for (var current = type; current is not null; current = current.BaseType)
        {
            var aliases = current.GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Select(_ => _.GetCustomAttribute<JsonPropertyNameAttribute>(inherit: false)?.Name).OfType<string>();
            foreach (var alias in aliases)
            {
                prefixLength = Math.Max(prefixLength, alias.Length - alias.TrimStart('_').Length + 1);
            }
        }

        return new string('_', prefixLength);
    }

    static bool IsSearchExhausted(Type type, HashSet<Type> visitedTypes, int depth) =>
        type == typeof(string) || depth >= 32 || !visitedTypes.Add(type);

    static bool IsDictionaryDefinition(Type genericTypeDefinition) =>
        genericTypeDefinition == typeof(IDictionary<,>) || genericTypeDefinition == typeof(IReadOnlyDictionary<,>);

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type JSON serialization uses types registered at startup that are preserved.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Derived type JSON serialization accesses well-known type properties that are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type JSON serialization uses types registered at startup that are safe for AOT.")]
    Dictionary<string, (object? Value, Type SerializationType)> CollectProperties(T value, JsonSerializerOptions options)
    {
        var type = value!.GetType();
        var properties = new Dictionary<string, (object? Value, Type SerializationType)>();

        foreach (var included in GetIncludedProperties(type, options))
        {
            var property = included.Property;
            var propertyValue = included.Get(value);
            if (included.ShouldIgnore(value, propertyValue))
            {
                continue;
            }

            var serializationType = HasDeclaredFamily(property.PropertyType)
                ? property.PropertyType
                : propertyValue?.GetType() ?? property.PropertyType;
            properties[property.Name.ToCamelCase()] = (propertyValue, serializationType);
        }

        var derivedTypeAttribute = type.GetCustomAttribute<DerivedTypeAttribute>();
        if (derivedTypeAttribute is not null)
        {
            properties[DerivedTypeIdProperty] = (derivedTypeAttribute.Identifier.ToString(), typeof(string));
        }

        return properties;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Derived type JSON serialization uses types registered at startup that are preserved.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Derived type JSON serialization uses types registered at startup that are safe for AOT.")]
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Derived type JSON serialization accesses well-known type properties that are preserved.")]
    IncludedProperty[] GetIncludedProperties(Type type, JsonSerializerOptions options) =>
        _includedProperties
            .GetValue(options ?? JsonSerializerOptions.Default, _ => new ConcurrentDictionary<Type, IncludedProperty[]>())
            .GetOrAdd(type, ResolveIncludedProperties, options);

    bool HasDeclaredFamily(Type type) => HasDeclaredFamily(type, [], 0);

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Declared property collection interfaces are preserved with the registered derived types.")]
    bool HasDeclaredFamily(Type type, HashSet<Type> visitedTypes, int depth)
    {
        if (IsSearchExhausted(type, visitedTypes, depth))
        {
            return false;
        }

        if (_derivedTypes.HasDerivatives(type))
        {
            return true;
        }

        if (type.IsArray)
        {
            return HasDeclaredFamily(type.GetElementType()!, visitedTypes, depth + 1);
        }

        return type.GetInterfaces().Prepend(type).Any(candidate => HasFamilyInCollectionArguments(candidate, visitedTypes, depth));
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Declared property collection interfaces are preserved with the registered derived types.")]
    bool HasFamilyInCollectionArguments(Type candidate, HashSet<Type> visitedTypes, int depth)
    {
        if (!candidate.IsGenericType)
        {
            return false;
        }

        var definition = candidate.GetGenericTypeDefinition();
        if (definition == typeof(IEnumerable<>))
        {
            return HasDeclaredFamily(candidate.GetGenericArguments()[0], visitedTypes, depth + 1);
        }

        return IsDictionaryDefinition(definition) && HasDeclaredFamily(candidate.GetGenericArguments()[1], visitedTypes, depth + 1);
    }

    sealed class RootWriteNamingPolicy(JsonNamingPolicy configuredPolicy, string prefix) : JsonNamingPolicy
    {
        public override string ConvertName(string name) => prefix + name;

        public string GetConfiguredName(string name) => name.StartsWith(prefix, StringComparison.Ordinal)
            ? configuredPolicy.ConvertName(name[prefix.Length..]) ?? throw new InvalidOperationException("The JSON naming policy returned a null property name.")
            : name;
    }

    sealed record IncludedProperty(PropertyInfo Property, Func<object, object?> Get, Func<object, object?, bool>? ShouldSerialize, JsonIgnoreCondition Condition)
    {
        readonly object? _defaultValue = CreateDefault(Property.PropertyType);

        public bool ShouldIgnore(object instance, object? propertyValue) =>
            (ShouldSerialize is not null && !ShouldSerialize(instance, propertyValue)) ||
            IgnoredByCondition(propertyValue);

        [UnconditionalSuppressMessage("Trimming", "IL2067", Justification = "Only value types are instantiated, which never need constructors.")]
        [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "Only value types are instantiated, which never need constructors.")]
        static object? CreateDefault(Type type) => type.IsValueType && Nullable.GetUnderlyingType(type) is null ? RuntimeHelpers.GetUninitializedObject(type) : null;

        bool IgnoredByCondition(object? propertyValue) => Condition switch
        {
            JsonIgnoreCondition.WhenWritingNull => propertyValue is null,
            JsonIgnoreCondition.WhenWritingDefault => propertyValue?.Equals(_defaultValue) ?? true,
            _ => false
        };
    }
}
