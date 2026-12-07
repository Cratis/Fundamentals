// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using OneOf;
using OneOf.Types;

namespace Cratis.Monads;

/// <summary>
/// Represents an optional value.
/// </summary>
/// <remarks>
/// Prefer <see cref="Some(TValue)"/> or <see cref="None()"/> to the OneOf-backed constructor.
/// Prefer <see cref="None()"/> to create an empty option and <see cref="TryGetNoneCase"/> or
/// <see cref="MatchCase{TMatch}"/> to handle absence instead of converting to or from <see cref="OneOf.Types.None"/>.
/// Deprecation of the OneOf-specific constructor and absence conversions is planned for the next major release.
/// </remarks>
/// <typeparam name="TValue">The type of the value.</typeparam>
[GenerateOneOf]
public partial class Option<TValue> : OneOfBase<TValue, None>, IMonadValue
{
    /// <summary>
    /// Gets whether value is present.
    /// </summary>
    public bool HasValue => IsT0;

    /// <inheritdoc/>
    [SuppressMessage("Design", "CA1033:Interface methods should be callable by child types", Justification = "IMonadValue is infrastructure-only and deliberately explicit. The type becomes sealed in Fundamentals 8 (Cratis/Fundamentals#1294).")]
    int IMonadValue.CaseIndex => Index;

    /// <inheritdoc/>
    object? IMonadValue.Value => Value;

    /// <summary>
    /// Creates a none <see cref="Option{T}"/>.
    /// </summary>
    /// <returns>The created <see cref="Option{T}"/>.</returns>
    public static Option<TValue> None() => default(None);

    /// <summary>
    /// Creates an option with the value case active.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The created option.</returns>
    public static Option<TValue> Some(TValue value) => new(OneOf<TValue, None>.FromT0(value));

    /// <summary>
    /// Gets the value from the active case.
    /// </summary>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain a value.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    [SuppressMessage("Naming", "CA1721:Property names should not match get methods", Justification = "Value is inherited from OneOfBase and is removed in Fundamentals 8 (Cratis/Fundamentals#1294).")]
    public TValue GetValue() =>
        IsT0 ? AsT0 : throw new InvalidOperationException("The active case does not contain a value.");

    /// <summary>
    /// Try to get the value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// /// /// /// <returns>A boolean indicating whether the value is present.</returns>
    public bool TryGetValue([NotNullWhen(true)] out TValue value) => TryPickT0(out value, out _);

    /// <summary>
    /// Gets the payload if the present value case is active.
    /// </summary>
    /// <param name="value">The payload of the case, or the default value if inactive.</param>
    /// <returns>Whether the case is active.</returns>
    public bool TryGetValueCase([MaybeNullWhen(false)] out TValue value) => TryPickT0(out value, out _);

    /// <summary>
    /// Gets the payload if the none case is active.
    /// </summary>
    /// <param name="unit">The payload of the case, or the default value if inactive.</param>
    /// <returns>Whether the case is active.</returns>
    public bool TryGetNoneCase([MaybeNullWhen(false)] out Unit unit)
    {
        unit = default;
        return !HasValue;
    }

    /// <summary>
    /// Returns the result of applying the callback for the active case.
    /// </summary>
    /// <typeparam name="TMatch">The type returned by the callbacks.</typeparam>
    /// <param name="onSome">The callback for the present value case.</param>
    /// <param name="onNone">The callback for the none case.</param>
    /// <returns>The result of the active callback.</returns>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public TMatch MatchCase<TMatch>(Func<TValue, TMatch>? onSome, Func<Unit, TMatch>? onNone) =>
        Match(onSome, onNone is null ? null : _ => onNone(default));

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSome">The callback for the present value case.</param>
    /// <param name="onNone">The callback for the none case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void SwitchCase(Action<TValue>? onSome, Action<Unit>? onNone) =>
        Switch(onSome, onNone is null ? null : _ => onNone(default));

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Option<TValue> CreateCase(int caseIndex, object? value) =>
        caseIndex == 0 ? Some((TValue)value!) : None();
}
