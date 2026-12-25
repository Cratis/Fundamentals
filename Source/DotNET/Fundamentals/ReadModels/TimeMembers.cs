// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Cratis.Concepts;
using Cratis.Reflection;

namespace Cratis.ReadModels;

/// <summary>
/// Finds the members that hold times within a type and everything it consists of.
/// </summary>
static class TimeMembers
{
    /// <summary>
    /// The deepest nesting of generic arguments that is followed.
    /// </summary>
    /// <remarks>
    /// A generic type can refer to an ever deeper construction of itself, such as Node{T} with a property of type Node{List{T}}, which would never end.
    /// </remarks>
    const int MaximumGenericNesting = 8;

    const BindingFlags DeclaredMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>
    /// Gets all members that hold times in a type, its base types and the types it consists of.
    /// </summary>
    /// <param name="root">The <see cref="Type"/> to start from.</param>
    /// <param name="derivedTypes">Known types that can be stored in place of a type they derive from.</param>
    /// <returns>The members, nearest to the root first and in the same order every time.</returns>
    internal static IEnumerable<MemberInfo> GetAllIn(Type root, IReadOnlyCollection<Type> derivedTypes)
    {
        var visited = new HashSet<Type>();
        var visitedLevels = new HashSet<Type>();
        var pending = new Queue<Type>(GetStoredTypes(root));

        while (pending.TryDequeue(out var type))
        {
            if (IsStoredAsValue(type) || !visited.Add(type)) continue;

            // A base type is only a level of the types deriving from it, which does not make it polymorphic. It is tracked separately for that reason.
            foreach (var member in GetLevels(type).Where(visitedLevels.Add).SelectMany(GetMembers))
            {
                var storedTypes = GetStoredTypes(GetMemberType(member));
                if (storedTypes.Any(IsTime))
                {
                    yield return member;
                }

                foreach (var storedType in storedTypes)
                {
                    pending.Enqueue(storedType);
                }
            }

            foreach (var storedType in derivedTypes.Where(_ => _.IsAssignableTo(type)).SelectMany(_ => GetStoredTypes(_)))
            {
                pending.Enqueue(storedType);
            }
        }
    }

    /// <summary>
    /// Gets the type that first declares a property, which for an overridden property is not the type overriding it.
    /// </summary>
    /// <param name="property">The <see cref="PropertyInfo"/> to get for.</param>
    /// <returns>The <see cref="Type"/> that first declares the property.</returns>
    internal static Type GetFirstDeclaringType(PropertyInfo property) =>
        (property.GetMethod ?? property.SetMethod)?.GetBaseDefinition().DeclaringType ?? property.DeclaringType!;

    static bool IsTime(Type type) => type == typeof(TimeOnly) || type.IsAssignableTo(typeof(ConceptAs<TimeOnly>));

    static bool IsStoredAsValue(Type type) => type == typeof(TimeOnly) || type.IsConcept();

    static bool IsFrameworkType(Type type) =>
        type.Namespace is { } name && (name == "System" || name.StartsWith("System.", StringComparison.Ordinal));

    static Type[] GetStoredTypes(Type? type) => GetStoredTypes(type, []);

    static Type[] GetStoredTypes(Type? type, HashSet<Type> seen)
    {
        // Arrays, nullables, collections and other generic framework types are looked through, to the types they hold.
        if (type is null) return [];
        if (type.IsGenericParameter || type.IsDelegate() || !seen.Add(type)) return [];
        if (IsStoredAsValue(type)) return [type];
        if (type.HasElementType) return GetStoredTypes(type.GetElementType(), seen);
        if (IsFrameworkType(type)) return [.. type.GetGenericArguments().SelectMany(_ => GetStoredTypes(_, seen))];
        if (GetGenericNesting(type) > MaximumGenericNesting) return [];

        return [type, .. GetElementTypes(type).SelectMany(_ => GetStoredTypes(_, seen))];
    }

    static int GetGenericNesting(Type type)
    {
        if (type.HasElementType) return 1 + GetGenericNesting(type.GetElementType()!);
        return type.IsGenericType ? 1 + type.GetGenericArguments().Max(GetGenericNesting) : 0;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "IEnumerable<T> is a BCL interface; its interface implementations are preserved by the runtime.")]
    static IEnumerable<Type> GetElementTypes(Type type) =>
        type.GetInterfaces()
            .Where(_ => _.IsGenericType && _.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(_ => _.GetGenericArguments()[0])
            .OrderBy(_ => _.ToString(), StringComparer.Ordinal);

    static IEnumerable<Type> GetLevels(Type type)
    {
        // What is stored for an interface is the type implementing it, and an interface can't declare a format.
        if (type.IsInterface) yield break;

        var isEnumerable = type.IsEnumerable();
        for (var level = type; level is not null && level != typeof(object); level = level.BaseType)
        {
            // The properties of a framework collection, such as Values, repeat its elements.
            if (isEnumerable && IsFrameworkType(level)) yield break;

            yield return level;
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Reflection on public members is used to check what is stored; callers are responsible for preserving required types.")]
    static IEnumerable<MemberInfo> GetMembers(Type type) =>
        type.GetProperties(DeclaredMembers)
            .Concat<MemberInfo>(type.GetFields(DeclaredMembers))
            .OrderBy(_ => _.Name, StringComparer.Ordinal);

    static Type? GetMemberType(MemberInfo member)
    {
        try
        {
            return member switch
            {
                FieldInfo field => field.FieldType,
                PropertyInfo { CanRead: true } property when
                    property.GetIndexParameters().Length == 0 &&
                    GetFirstDeclaringType(property) == property.DeclaringType => property.PropertyType,

                // An indexer, a write-only property or an override does not hold a value of its own.
                _ => null
            };
        }
        catch (Exception exception) when (exception is TypeLoadException or FileNotFoundException or FileLoadException or BadImageFormatException)
        {
            // A type from an assembly that is not present can't be stored, and must not get in the way of a read model that otherwise works.
            return null;
        }
    }
}
