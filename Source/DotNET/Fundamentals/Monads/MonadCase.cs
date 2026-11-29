// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace Cratis.Monads;

/// <summary>
/// Stores an active monad case and its payload.
/// </summary>
/// <param name="Index">The zero-based case index.</param>
/// <param name="Value">The active payload.</param>
internal readonly record struct MonadCase(int Index, object? Value)
{
    /// <summary>
    /// Reads the payload of the requested case.
    /// </summary>
    /// <typeparam name="T">The declared payload type.</typeparam>
    /// <param name="index">The requested case index.</param>
    /// <param name="message">An optional error message for an inactive case.</param>
    /// <returns>The active payload.</returns>
    /// <exception cref="InvalidOperationException">The requested case is not active.</exception>
    public T Get<T>(int index, string? message = null) =>
        Index == index ? (T)Value! : throw new InvalidOperationException(message ?? $"Cannot return as T{index} as result is T{Index}");

    /// <summary>
    /// Attempts to read the payload of the requested case.
    /// </summary>
    /// <typeparam name="T">The declared payload type.</typeparam>
    /// <param name="index">The requested case index.</param>
    /// <param name="value">The active payload, or the default value if the case is inactive.</param>
    /// <returns>Whether the requested case is active.</returns>
    public bool TryGet<T>(int index, [MaybeNullWhen(false)] out T value)
    {
        if (Index == index)
        {
            value = (T)Value!;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// Applies a callback to the active payload and returns its result.
    /// </summary>
    /// <typeparam name="T">The declared payload type.</typeparam>
    /// <typeparam name="TMatch">The type returned by the callback.</typeparam>
    /// <param name="callback">The callback selected by the active case.</param>
    /// <returns>The result of the callback.</returns>
    /// <exception cref="InvalidOperationException">The callback is null.</exception>
    public TMatch Match<T, TMatch>(Func<T, TMatch>? callback) =>
        callback is not null ? callback((T)Value!) : throw new InvalidOperationException();

    /// <summary>
    /// Invokes a callback with the active payload.
    /// </summary>
    /// <typeparam name="T">The declared payload type.</typeparam>
    /// <param name="callback">The callback selected by the active case.</param>
    /// <exception cref="InvalidOperationException">The callback is null.</exception>
    public void Switch<T>(Action<T>? callback)
    {
        if (callback is null)
        {
            throw new InvalidOperationException();
        }

        callback((T)Value!);
    }

    /// <summary>
    /// Formats the active payload with its declared case type.
    /// </summary>
    /// <typeparam name="T">The declared payload type.</typeparam>
    /// <returns>The declared case type and payload as text.</returns>
    public string Format<T>() => $"{typeof(T).FullName}: {Value?.ToString()}";
}
