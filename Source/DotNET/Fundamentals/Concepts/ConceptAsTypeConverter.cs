// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;

namespace Cratis.Concepts;

/// <summary>
/// Represents a <see cref="TypeConverter"/> for handling conversion of concept as represented as its value type.
/// </summary>
/// <remarks>
/// Text is always culture invariant, whichever culture is asked for, so that it reads back as the same value everywhere.
/// </remarks>
/// <typeparam name="TConcept">Type of concept.</typeparam>
/// <typeparam name="TValue">Type of value.</typeparam>
public class ConceptAsTypeConverter<TConcept, TValue> : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => IsConceptValueType(sourceType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        ConceptFactory.CreateConceptInstance(typeof(TConcept), value is string text ? ConceptValueText.Read(typeof(TConcept).GetConceptValueType(), text) : value);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => IsConceptValueType(destinationType);

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        var conceptValue = value?.GetConceptValue();
        return destinationType == typeof(string) ? ConceptValueText.Write(typeof(TConcept).GetConceptValueType(), conceptValue) : conceptValue;
    }

    static bool IsConceptValueType(Type? type) => type == typeof(TValue) || type == typeof(string);
}
