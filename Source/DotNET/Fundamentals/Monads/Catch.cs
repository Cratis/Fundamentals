// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that potentially produce an <see cref="Exception"/>.
/// </summary>
public sealed class Catch : IMonadValue
{
    readonly MonadCase _case;

    Catch(int caseIndex, object? value) => _case = new(caseIndex, value);

    /// <summary>
    /// Gets a value indicating whether the execution was successful.
    /// </summary>
    public bool IsSuccess => _case.Index == 0;

    /// <inheritdoc/>
    int IMonadValue.CaseIndex => _case.Index;

    /// <inheritdoc/>
    object? IMonadValue.Value => _case.Value;

    public static implicit operator Catch(Exception error) => Failed(error);
    public static explicit operator Exception(Catch obj) => obj._case.Get<Exception>(1);

    /// <summary>
    /// Creates a failed <see cref="Catch"/>.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <returns>The created <see cref="Catch"/>.</returns>
    public static Catch Failed(Exception error) => new(1, error);

    /// <summary>
    /// Creates a successful <see cref="Catch"/>.
    /// </summary>
    /// <returns>The created <see cref="Catch"/>.</returns>
    public static Catch Success() => new(0, default(Unit));

    /// <summary>
    /// Creates a successful <see cref="Catch{TResult}"/>.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="result">The result.</param>
    /// <returns>The created <see cref="Catch"/>.</returns>
    public static Catch<TResult> Success<TResult>(TResult result) => Catch<TResult>.Success(result);

    /// <summary>
    /// Creates a failed <see cref="Catch{TResult}"/>.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="error">The optional error.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Catch<TResult> Failed<TResult>(Exception error) => Catch<TResult>.Failed(error);

    /// <summary>
    /// Creates a failed <see cref="Catch{T, TErrorType}"/>.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <typeparam name="TError">The error type.</typeparam>
    /// <param name="error">The error.</param>
    /// <returns>The created <see cref="Result{T, TErrorType}"/>.</returns>
    public static Catch<TResult, TError> Failed<TResult, TError>(TError error) => Catch<TResult, TError>.Failed(error);

    /// <summary>
    /// Creates a successful <see cref="Catch{T, TErrorType}"/>.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <typeparam name="TError">The error type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The created <see cref="Result{T, TErrorType}"/>.</returns>
    public static Catch<TResult, TError> Success<TResult, TError>(TResult value) => Catch<TResult, TError>.Success(value);

    /// <summary>
    /// Creates a catch with the exception case active.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The created catch.</returns>
    public static Catch Faulted(Exception exception) => Failed(exception);

    /// <summary>
    /// Creates a catch with the exception case active.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="exception">The exception.</param>
    /// <returns>The created catch.</returns>
    public static Catch<TResult> Faulted<TResult>(Exception exception) => Catch<TResult>.Faulted(exception);

    /// <summary>
    /// Creates a catch with the exception case active.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <typeparam name="TError">The type of the typed error.</typeparam>
    /// <param name="exception">The exception.</param>
    /// <returns>The created catch.</returns>
    public static Catch<TResult, TError> Faulted<TResult, TError>(Exception exception) => Catch<TResult, TError>.Faulted(exception);

    /// <summary>
    /// Gets the exception from the active case.
    /// </summary>
    /// <returns>The exception.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an exception.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public Exception GetException() =>
        _case.Get<Exception>(1, "The active case does not contain an exception.");

    /// <summary>
    /// Try to get the error.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>A boolean indicating whether the error was present.</returns>
    public bool TryGetException([MaybeNullWhen(false)] out Exception error) => _case.TryGet(1, out error) && error is not null;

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
    public TMatch Match<TMatch>(Func<Unit, TMatch>? onSuccess, Func<Exception, TMatch>? onException) =>
        IsSuccess ? _case.Match(onSuccess) : _case.Match(onException);

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void Switch(Action<Unit>? onSuccess, Action<Exception>? onException)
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
        ReferenceEquals(this, obj) || (obj is Catch other && _case == other._case);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(typeof(Catch), _case.Index, _case.Value);

    /// <inheritdoc/>
    public override string ToString() =>
        IsSuccess ? _case.Format<Unit>() : _case.Format<Exception>();
}
