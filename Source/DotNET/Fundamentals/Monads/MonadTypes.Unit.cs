// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf.Types;

namespace Cratis.Monads;

public static partial class MonadTypes
{
    /// <summary>
    /// Gets the case types in index order, using <see cref="Unit"/> for synthetic empty cases.
    /// </summary>
    /// <param name="closedMonadType">The closed monad type.</param>
    /// <returns>The case types. Declared payload types are unchanged.</returns>
    /// <exception cref="ArgumentException"><paramref name="closedMonadType"/> is not a closed monad type.</exception>
    public static IReadOnlyList<Type> GetCaseTypesWithUnit(Type closedMonadType)
    {
        var caseTypes = GetCaseTypes(closedMonadType);
        if (GetEmptyCaseIndex(closedMonadType) is not int emptyCaseIndex)
        {
            return caseTypes;
        }

        var types = caseTypes.ToArray();
        types[emptyCaseIndex] = typeof(Unit);
        return Array.AsReadOnly(types);
    }

    /// <summary>
    /// Gets the active payload, representing synthetic empty cases of supported monads as <see cref="Unit"/>.
    /// </summary>
    /// <param name="monad">The monad to read.</param>
    /// <returns>The active payload.</returns>
    public static object? GetCaseValueWithUnit(IMonadValue monad)
    {
        ArgumentNullException.ThrowIfNull(monad);
        return GetEmptyCaseIndex(monad.GetType()) == monad.CaseIndex ? default(Unit) : monad.Value;
    }

    /// <summary>
    /// Creates a monad from its case index and payload, accepting <see cref="Unit"/> for synthetic empty cases.
    /// </summary>
    /// <param name="closedMonadType">The closed monad type.</param>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload, which must be assignable to the case type.</param>
    /// <returns>The monad with the specified active case and payload.</returns>
    /// <exception cref="ArgumentException">The type is not a closed monad, the case index is invalid, or the payload does not match the case type.</exception>
    public static object CreateWithUnit(Type closedMonadType, int caseIndex, object? value)
    {
        ArgumentNullException.ThrowIfNull(closedMonadType);
        if (GetEmptyCaseIndex(closedMonadType) != caseIndex)
        {
            return Create(closedMonadType, caseIndex, value);
        }

        if (value is not Unit)
        {
            throw new ArgumentException($"The value for case {caseIndex} must be assignable to {typeof(Unit)}.", nameof(value));
        }

        return Create(closedMonadType, caseIndex, default(None));
    }

    static int? GetEmptyCaseIndex(Type monadType)
    {
        if (monadType.ContainsGenericParameters)
        {
            return null;
        }

        var definition = monadType.IsGenericType ? monadType.GetGenericTypeDefinition() : monadType;
        if (definition == typeof(Option<>))
        {
            return 1;
        }

        return definition == typeof(Catch) || definition == typeof(Result<>) ? 0 : null;
    }
}
