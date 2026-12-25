// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;
using Cratis.Serialization;
using Cratis.Types;

namespace Cratis.ReadModels;

/// <summary>
/// Resolves the <see cref="TimeStorageFormat"/> that applies to types, properties and read models.
/// </summary>
/// <remarks>
/// <para>
/// Everything that stores or queries the times of a read model has to use this resolver, so that all of them get the same answer.
/// A time is a <see cref="TimeOnly"/> or a concept based on it, nullable or not.
/// </para>
/// <para>
/// The format comes from the type with the member that holds the time. <see cref="TimeStorageAttribute"/> has no effect on a concept
/// or on a collection of times.
/// </para>
/// </remarks>
public static class TimeStorageResolver
{
#pragma warning disable IDE0028 // ConditionalWeakTable has no single-argument Add, so a collection expression is not possible.
    static readonly ConditionalWeakTable<ITypes, Type[]> _derivedTypesPerUniverse = new();
#pragma warning restore IDE0028

    /// <summary>
    /// Gets the format a type declares for the times it holds.
    /// </summary>
    /// <param name="type">The <see cref="Type"/> to get for.</param>
    /// <returns>The format from the <see cref="TimeStorageAttribute"/> on the type itself, <see cref="TimeStorageFormat.Date"/> if it has none.</returns>
    /// <remarks>
    /// <para>
    /// The attribute is never inherited from a base type. A constructed generic type uses the attribute on its definition.
    /// </para>
    /// <para>
    /// Use this for building the mapping of a single type. It does not check anything; use <see cref="GetFormatForReadModel"/> for that.
    /// </para>
    /// </remarks>
    public static TimeStorageFormat GetDeclaredFormat(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return type.GetCustomAttribute<TimeStorageAttribute>(false)?.Format ?? TimeStorageFormat.Date;
    }

    /// <summary>
    /// Gets the format for the times in a property.
    /// </summary>
    /// <param name="property">The <see cref="PropertyInfo"/> to get for.</param>
    /// <returns>The format declared by the type that declares the property.</returns>
    /// <remarks>
    /// An overridden property gets the format of the type that first declares it, not of the type that overrides it.
    /// The type the property was reached through does not matter. For a property on an interface, ask for the property on the stored type instead,
    /// since an interface can't declare a format.
    /// </remarks>
    public static TimeStorageFormat GetFormatForProperty(PropertyInfo property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return GetDeclaredFormat(TimeMembers.GetFirstDeclaringType(property));
    }

    /// <summary>
    /// Gets the format for all the times in a read model, after checking that every type in it that holds times has the same format.
    /// </summary>
    /// <param name="readModelType">The <see cref="Type"/> of the read model.</param>
    /// <param name="types">
    /// The <see cref="ITypes"/> to find types adorned with <see cref="DerivedTypeAttribute"/> in. Everything that stores or queries the same
    /// read model has to pass the same set of types, otherwise one can refuse a read model that another accepts.
    /// </param>
    /// <returns>The format declared on the read model.</returns>
    /// <exception cref="InconsistentTimeStorageFormat">Thrown when a type in the read model holds times in another format.</exception>
    /// <remarks>
    /// <para>
    /// The check covers the public instance properties and fields of the read model, its base types and the types nested in it, including the ones
    /// in collections and dictionaries, and the derived types of all of these. Read-only properties count as well, and so do members that
    /// the database mapping ignores. A type that holds no times itself can have any format. A read model where no type has the attribute is never refused.
    /// </para>
    /// <para>
    /// Members of type <see cref="object"/>, dynamic or a non-generic collection can't be checked. Framework types are only checked themselves
    /// as the base type of another type, otherwise only the types they are constructed with are. For an interface, the derived types found in <paramref name="types"/> are checked instead of its own members.
    /// </para>
    /// <para>
    /// For each generic type definition, at most 256 different constructions are checked, and none with generic arguments and arrays nested more than 16 levels deep.
    /// Only generic types that refer to ever deeper constructions of themselves are expected to reach this.
    /// </para>
    /// <para>
    /// The check uses reflection on every call, so keep the result. In a trimmed application it only sees the members that are preserved.
    /// </para>
    /// </remarks>
    public static TimeStorageFormat GetFormatForReadModel(Type readModelType, ITypes types)
    {
        ArgumentNullException.ThrowIfNull(readModelType);
        ArgumentNullException.ThrowIfNull(types);

        var format = GetDeclaredFormat(readModelType);
        var derivedTypes = _derivedTypesPerUniverse.GetValue(types, GetDerivedTypesIn);
        foreach (var member in TimeMembers.GetAllIn(readModelType, derivedTypes))
        {
            var declaringType = member.DeclaringType!;
            var declaredFormat = GetDeclaredFormat(declaringType);
            if (declaredFormat != format)
            {
                throw new InconsistentTimeStorageFormat(readModelType, format, declaringType, member.Name, declaredFormat);
            }
        }

        return format;
    }

    static Type[] GetDerivedTypesIn(ITypes types) =>
    [
        .. types.All
            .Where(_ => Attribute.IsDefined(_, typeof(DerivedTypeAttribute), false))
            .OrderBy(_ => _.AssemblyQualifiedName, StringComparer.Ordinal)
    ];
}
