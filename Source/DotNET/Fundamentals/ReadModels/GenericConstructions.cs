// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.ReadModels;

/// <summary>
/// Limits the constructions of generic types that are followed when walking through the types something consists of.
/// </summary>
/// <remarks>
/// A generic type can refer to ever deeper constructions of itself, such as Node{T} with a property of type Node{List{T}}.
/// With one such member the walk never ends, and with several the number of constructions multiplies for every level.
/// </remarks>
sealed class GenericConstructions
{
    /// <summary>
    /// The deepest nesting of generic arguments and arrays that is followed.
    /// </summary>
    const int MaximumNesting = 16;

    /// <summary>
    /// The number of different constructions that is followed for each generic type definition.
    /// </summary>
    const int MaximumPerDefinition = 256;

    readonly Dictionary<Type, HashSet<Type>> _followed = [];

    /// <summary>
    /// Check whether a type should be followed. The answer for a type that has been followed stays the same.
    /// </summary>
    /// <param name="type">The <see cref="Type"/> to check.</param>
    /// <returns>True if it should be followed, false if it exceeds the limits.</returns>
    internal bool ShouldFollow(Type type)
    {
        if (!type.IsGenericType) return true;

        var definition = type.GetGenericTypeDefinition();
        if (!_followed.TryGetValue(definition, out var constructions))
        {
            _followed[definition] = constructions = [];
        }

        if (constructions.Contains(type)) return true;
        if (constructions.Count >= MaximumPerDefinition || GetNesting(type) > MaximumNesting) return false;

        return constructions.Add(type);
    }

    static int GetNesting(Type type)
    {
        if (type.HasElementType) return 1 + GetNesting(type.GetElementType()!);
        return type.IsGenericType ? 1 + type.GetGenericArguments().Distinct().Max(GetNesting) : 0;
    }
}
