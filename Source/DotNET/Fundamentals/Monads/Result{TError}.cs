// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that returns success or a specific error.
/// </summary>
/// <typeparam name="TError">The type of the error.</typeparam>
public sealed class Result<TError> : IMonadValue
{
    readonly MonadCase _case;

    Result(int caseIndex, object? value) => _case = new(caseIndex, value);

    /// <summary>
    /// Gets a value indicating whether the execution was successful.
    /// </summary>
    public bool IsSuccess => _case.Index == 0;

    /// <inheritdoc/>
    int IMonadValue.CaseIndex => _case.Index;

    /// <inheritdoc/>
    object? IMonadValue.Value => _case.Value;

    public static implicit operator Result<TError>(TError error) => Failed(error);

    public static explicit operator TError(Result<TError> obj) => obj._case.Get<TError>(1);

    /// <summary>
    /// Creates a failed <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Result<TError> Failed(TError error) => new(1, error);

    /// <summary>
    /// Creates a successful <see cref="Result{T}"/>.
    /// </summary>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Result<TError> Success() => new(0, default(Unit));

    /// <summary>
    /// Gets the error from the active case.
    /// </summary>
    /// <returns>The error.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an error.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TError GetError() =>
        _case.Get<TError>(1, "The active case does not contain an error.");

    /// <summary>
    /// Try to get the error.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>A boolean indicating whether the error was present.</returns>
    public bool TryGetError([MaybeNullWhen(false)] out TError error) => _case.TryGet(1, out error);

    /// <summary>
    /// Returns the result of applying the callback for the active case.
    /// </summary>
    /// <typeparam name="TMatch">The type returned by the callbacks.</typeparam>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onError">The callback for the typed error case.</param>
    /// <returns>The result of the active callback.</returns>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public TMatch Match<TMatch>(Func<Unit, TMatch>? onSuccess, Func<TError, TMatch>? onError) =>
        IsSuccess ? _case.Match(onSuccess) : _case.Match(onError);

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onError">The callback for the typed error case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void Switch(Action<Unit>? onSuccess, Action<TError>? onError)
    {
        if (IsSuccess)
        {
            _case.Switch(onSuccess);
        }
        else
        {
            _case.Switch(onError);
        }
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj) || (obj is Result<TError> other && _case == other._case);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(typeof(Result<TError>), _case.Index, _case.Value);

    /// <inheritdoc/>
    public override string ToString() =>
        IsSuccess ? _case.Format<Unit>() : _case.Format<TError>();

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Result<TError> CreateCase(int caseIndex, object? value) =>
        caseIndex == 0 ? Success() : Failed((TError)value!);
}
