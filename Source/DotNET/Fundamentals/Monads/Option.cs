// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace Cratis.Monads;

/// <summary>
/// Represents an optional value.
/// </summary>
/// <typeparam name="TValue">The type of the value.</typeparam>
public sealed class Option<TValue> : IMonadValue
{
    readonly MonadCase _case;

    Option(int caseIndex, object? value) => _case = new(caseIndex, value);

    /// <summary>
    /// Gets whether value is present.
    /// </summary>
    public bool HasValue => _case.Index == 0;

    /// <inheritdoc/>
    int IMonadValue.CaseIndex => _case.Index;

    /// <inheritdoc/>
    object? IMonadValue.Value => _case.Value;

    public static implicit operator Option<TValue>(TValue value) => Some(value);
    public static explicit operator TValue(Option<TValue> obj) => obj._case.Get<TValue>(0);

    /// <summary>
    /// Creates a none <see cref="Option{T}"/>.
    /// </summary>
    /// <returns>The created <see cref="Option{T}"/>.</returns>
    public static Option<TValue> None() => new(1, default(Unit));

    /// <summary>
    /// Creates an option with the value case active.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The created option.</returns>
    public static Option<TValue> Some(TValue value) => new(0, value);

    /// <summary>
    /// Gets the value from the active case.
    /// </summary>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain a value.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TValue GetValue() =>
        _case.Get<TValue>(0, "The active case does not contain a value.");

    /// <summary>
    /// Try to get the value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>A boolean indicating whether the value is present.</returns>
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value) => _case.TryGet(0, out value);

    /// <summary>
    /// Returns the result of applying the callback for the active case.
    /// </summary>
    /// <typeparam name="TMatch">The type returned by the callbacks.</typeparam>
    /// <param name="onSome">The callback for the present value case.</param>
    /// <param name="onNone">The callback for the empty case.</param>
    /// <returns>The result of the active callback.</returns>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public TMatch Match<TMatch>(Func<TValue, TMatch>? onSome, Func<Unit, TMatch>? onNone) =>
        HasValue ? _case.Match(onSome) : _case.Match(onNone);

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSome">The callback for the present value case.</param>
    /// <param name="onNone">The callback for the empty case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void Switch(Action<TValue>? onSome, Action<Unit>? onNone)
    {
        if (HasValue)
        {
            _case.Switch(onSome);
        }
        else
        {
            _case.Switch(onNone);
        }
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj) || (obj is Option<TValue> other && _case == other._case);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(typeof(Option<TValue>), _case.Index, _case.Value);

    /// <inheritdoc/>
    public override string ToString() =>
        HasValue ? _case.Format<TValue>() : _case.Format<Unit>();

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Option<TValue> CreateCase(int caseIndex, object? value) =>
        caseIndex == 0 ? Some((TValue)value!) : None();
}
