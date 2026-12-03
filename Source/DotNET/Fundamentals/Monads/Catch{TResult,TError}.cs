// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that can return a result, an error or potentially produce an <see cref="Exception"/>.
/// </summary>
/// <typeparam name="TResult">The result type.</typeparam>
/// <typeparam name="TError">The error type.</typeparam>
public sealed class Catch<TResult, TError> : IMonadValue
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

    public static implicit operator Catch<TResult, TError>(TResult value) => Success(value);
    public static implicit operator Catch<TResult, TError>(Exception error) => Faulted(error);
    public static implicit operator Catch<TResult, TError>(TError errorType) => Failed(errorType);

    public static explicit operator TResult(Catch<TResult, TError> obj) => obj._case.Get<TResult>(0);
    public static explicit operator TError(Catch<TResult, TError> obj) => obj._case.Get<TError>(1);
    public static explicit operator Exception(Catch<TResult, TError> obj) => obj._case.Get<Exception>(2);

    /// <summary>
    /// Creates a failed <see cref="Catch{T, TErrorType}"/>.
    /// </summary>
    /// <param name="error">The error type.</param>
    /// <returns>The created <see cref="Result{T, TErrorType}"/>.</returns>
    public static Catch<TResult, TError> Failed(TError error) => new(1, error);

    /// <summary>
    /// Creates a successful <see cref="Catch{T, TErrorType}"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The created <see cref="Result{T, TErrorType}"/>.</returns>
    public static Catch<TResult, TError> Success(TResult value) => new(0, value);

    /// <summary>
    /// Creates a catch with the exception case active.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The created catch.</returns>
    public static Catch<TResult, TError> Faulted(Exception exception) => new(2, exception);

    /// <summary>
    /// Gets the result from the active case.
    /// </summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain a result.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TResult GetResult() =>
        _case.Get<TResult>(0, "The active case does not contain a result.");

    /// <summary>
    /// Gets the error from the active case.
    /// </summary>
    /// <returns>The error.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an error.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TError GetError() =>
        _case.Get<TError>(1, "The active case does not contain an error.");

    /// <summary>
    /// Gets the exception from the active case.
    /// </summary>
    /// <returns>The exception.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an exception.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public Exception GetException() =>
        _case.Get<Exception>(2, "The active case does not contain an exception.");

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
    public bool TryGetError([MaybeNullWhen(false)] out TError error) => _case.TryGet(1, out error);

    /// <summary>
    /// Try to get the exception.
    /// </summary>
    /// <param name="error">The optional exception.</param>
    /// <returns>A boolean indicating whether the exception was present.</returns>
    public bool TryGetException([MaybeNullWhen(false)] out Exception error) => _case.TryGet(2, out error);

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
    /// <param name="onError">The callback for the typed error case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <returns>The result of the active callback.</returns>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public TMatch Match<TMatch>(Func<TResult, TMatch>? onSuccess, Func<TError, TMatch>? onError, Func<Exception, TMatch>? onException) =>
        _case.Index switch
        {
            0 => _case.Match(onSuccess),
            1 => _case.Match(onError),
            _ => _case.Match(onException),
        };

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onError">The callback for the typed error case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void Switch(Action<TResult>? onSuccess, Action<TError>? onError, Action<Exception>? onException)
    {
        switch (_case.Index)
        {
            case 0:
                _case.Switch(onSuccess);
                break;
            case 1:
                _case.Switch(onError);
                break;
            default:
                _case.Switch(onException);
                break;
        }
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj) || (obj is Catch<TResult, TError> other && _case == other._case);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(typeof(Catch<TResult, TError>), _case.Index, _case.Value);

    /// <inheritdoc/>
    public override string ToString() =>
        _case.Index switch
        {
            0 => _case.Format<TResult>(),
            1 => _case.Format<TError>(),
            _ => _case.Format<Exception>(),
        };

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Catch<TResult, TError> CreateCase(int caseIndex, object? value) =>
        caseIndex switch
        {
            0 => Success((TResult)value!),
            1 => Failed((TError)value!),
            _ => Faulted((Exception)value!),
        };
}
