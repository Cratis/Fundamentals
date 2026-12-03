// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that can return a result or potentially produce an <see cref="Exception"/>.
/// </summary>
/// <typeparam name="TResult">The result type.</typeparam>
public sealed class Catch<TResult> : IMonadValue
{
    readonly MonadCase _case;

    Catch(int caseIndex, object? value) => _case = new(caseIndex, value);

    /// <summary>
    /// Gets a value indicating whether the execution was successful, meaning it has a result.
    /// </summary>
    public bool IsSuccess => _case.Index == 0;

    /// <inheritdoc/>
    int IMonadValue.CaseIndex => _case.Index;

    /// <inheritdoc/>
    object? IMonadValue.Value => _case.Value;

    public static implicit operator Catch<TResult>(TResult value) => Success(value);
    public static implicit operator Catch<TResult>(Exception error) => Failed(error);
    public static explicit operator Exception(Catch<TResult> obj) => obj._case.Get<Exception>(1);
    public static explicit operator TResult(Catch<TResult> obj) => obj._case.Get<TResult>(0);

    /// <summary>
    /// Creates a failed <see cref="Catch{T}"/>.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Catch<TResult> Failed(Exception error) => new(1, error);

    /// <summary>
    /// Creates a successful <see cref="Catch{T}"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Catch<TResult> Success(TResult value) => new(0, value);

    /// <summary>
    /// Creates a catch with the exception case active.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The created catch.</returns>
    public static Catch<TResult> Faulted(Exception exception) => Failed(exception);

    /// <summary>
    /// Gets the result from the active case.
    /// </summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain a result.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TResult GetResult() =>
        _case.Get<TResult>(0, "The active case does not contain a result.");

    /// <summary>
    /// Gets the exception from the active case.
    /// </summary>
    /// <returns>The exception.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an exception.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public Exception GetException() =>
        _case.Get<Exception>(1, "The active case does not contain an exception.");

    /// <summary>
    /// Try to get the result <typeparamref name="TResult"/>.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>A boolean indicating whether the result was present.</returns>
    public bool TryGetResult([MaybeNullWhen(false)] out TResult result) => _case.TryGet(0, out result);

    /// <summary>
    /// Try to get the error.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>A boolean indicating whether the error was present.</returns>
    public bool TryGetException([MaybeNullWhen(false)] out Exception error) => _case.TryGet(1, out error);

    /// <summary>
    /// Rethrows the <see cref="Exception"/> error if any, preserving the correct stack trace.
    /// </summary>
    public void RethrowError()
    {
        if (TryGetException(out var error))
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }

    /// <summary>
    /// Returns the result of applying the callback for the active case.
    /// </summary>
    /// <typeparam name="TMatch">The type returned by the callbacks.</typeparam>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <returns>The result of the active callback.</returns>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public TMatch Match<TMatch>(Func<TResult, TMatch>? onSuccess, Func<Exception, TMatch>? onException) =>
        IsSuccess ? _case.Match(onSuccess) : _case.Match(onException);

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void Switch(Action<TResult>? onSuccess, Action<Exception>? onException)
    {
        if (IsSuccess)
        {
            _case.Switch(onSuccess);
        }
        else
        {
            _case.Switch(onException);
        }
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj) || (obj is Catch<TResult> other && _case == other._case);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(typeof(Catch<TResult>), _case.Index, _case.Value);

    /// <inheritdoc/>
    public override string ToString() =>
        IsSuccess ? _case.Format<TResult>() : _case.Format<Exception>();

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Catch<TResult> CreateCase(int caseIndex, object? value) =>
        caseIndex == 0 ? Success((TResult)value!) : Faulted((Exception)value!);
}
