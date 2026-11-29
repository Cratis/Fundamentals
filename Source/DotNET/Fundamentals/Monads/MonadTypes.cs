// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Cratis.Monads;

/// <summary>
/// Identifies monad types and reconstructs values from their case index and payload.
/// </summary>
public static class MonadTypes
{
    /// <summary>
    /// Determines whether a type is one of the supported monads, including open generic definitions.
    /// </summary>
    /// <param name="type">The type to check.</param>
    /// <returns>Whether the type is a supported monad.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is null.</exception>
    public static bool IsMonad(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        return definition == typeof(Result<>) ||
            definition == typeof(Result<,>) ||
            definition == typeof(Option<>) ||
            definition == typeof(Catch) ||
            definition == typeof(Catch<>) ||
            definition == typeof(Catch<,>);
    }

    /// <summary>
    /// Gets the types of the cases of a closed monad, in case index order.
    /// </summary>
    /// <param name="closedMonadType">The closed monad type.</param>
    /// <returns>The case types, including <see cref="Unit"/> for synthetic empty cases.</returns>
    /// <exception cref="ArgumentException"><paramref name="closedMonadType"/> is not a closed monad type.</exception>
    public static IReadOnlyList<Type> GetCaseTypes(Type closedMonadType)
    {
        ArgumentNullException.ThrowIfNull(closedMonadType);
        if (closedMonadType.ContainsGenericParameters || !IsMonad(closedMonadType))
        {
            throw new ArgumentException("The type must be a supported closed monad type.", nameof(closedMonadType));
        }

        if (closedMonadType == typeof(Catch))
        {
            return Array.AsReadOnly<Type>([typeof(Unit), typeof(Exception)]);
        }

        var arguments = closedMonadType.GetGenericArguments();
        var definition = closedMonadType.GetGenericTypeDefinition();
        if (definition == typeof(Result<>))
        {
            return Array.AsReadOnly<Type>([typeof(Unit), arguments[0]]);
        }

        if (definition == typeof(Result<,>))
        {
            return Array.AsReadOnly(arguments);
        }

        if (definition == typeof(Option<>))
        {
            return Array.AsReadOnly<Type>([arguments[0], typeof(Unit)]);
        }

        return Array.AsReadOnly<Type>([.. arguments, typeof(Exception)]);
    }

    /// <summary>
    /// Creates a monad with the given active case and payload.
    /// </summary>
    /// <param name="closedMonadType">The closed monad type.</param>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload, which must be assignable to the case type.</param>
    /// <returns>The monad with the specified active case and payload.</returns>
    /// <exception cref="ArgumentException">The type is not a closed monad, the case index is invalid, or the payload does not match the case type.</exception>
    [DynamicDependency(nameof(Result<int>.CreateCase), typeof(Result<>))]
    [DynamicDependency(nameof(Result<int, int>.CreateCase), typeof(Result<,>))]
    [DynamicDependency(nameof(Option<int>.CreateCase), typeof(Option<>))]
    [DynamicDependency(nameof(Catch<int>.CreateCase), typeof(Catch<>))]
    [DynamicDependency(nameof(Catch<int, int>.CreateCase), typeof(Catch<,>))]
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Only the validated monad types are reflected on, and their case factories are preserved by the explicit dependencies.")]
    public static object Create(Type closedMonadType, int caseIndex, object? value)
    {
        var caseTypes = GetCaseTypes(closedMonadType);
        if (caseIndex < 0 || caseIndex >= caseTypes.Count)
        {
            throw new ArgumentException("The case index is outside the range of cases for the monad type.", nameof(caseIndex));
        }

        var caseType = caseTypes[caseIndex];
        var isValidValue = value is null
            ? !caseType.IsValueType || Nullable.GetUnderlyingType(caseType) is not null
            : caseType.IsInstanceOfType(value);
        if (!isValidValue)
        {
            throw new ArgumentException($"The value for case {caseIndex} must be assignable to {caseType}.", nameof(value));
        }

        if (closedMonadType == typeof(Catch))
        {
            return caseIndex == 0 ? Catch.Success() : Catch.Faulted((Exception)value!);
        }

        return closedMonadType.GetMethod(nameof(Option<int>.CreateCase), BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [caseIndex, value])!;
    }
}
