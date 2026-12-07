// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using OneOf;
using OneOf.Types;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that potentially produce an <see cref="Exception"/>.
/// </summary>
public class Catch : OneOfBase<None, Exception>, IMonadValue
{
    Catch(OneOf<None, Exception> input)
        : base(input)
    {
    }

    /// <summary>
    /// Gets a value indicating whether the execution was successful.
    /// </summary>
    public bool IsSuccess => IsT0;

    /// <inheritdoc/>
    [SuppressMessage("Design", "CA1033:Interface methods should be callable by child types", Justification = "IMonadValue is infrastructure-only and deliberately explicit. The type becomes sealed in Fundamentals 8 (Cratis/Fundamentals#1294).")]
    int IMonadValue.CaseIndex => Index;

    /// <inheritdoc/>
    object? IMonadValue.Value => Value;

    public static implicit operator Catch(Exception error) => Failed(error);
    public static explicit operator Exception(Catch obj) => obj.AsT1;

    /// <summary>
    /// Creates a failed <see cref="Catch"/>.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <returns>The created <see cref="Catch"/>.</returns>
    public static Catch Failed(Exception error) => new(OneOf<None, Exception>.FromT1(error));

    /// <summary>
    /// Creates a successful <see cref="Catch"/>.
    /// </summary>
    /// <returns>The created <see cref="Catch"/>.</returns>
    public static Catch Success() => new(OneOf<None, Exception>.FromT0(default));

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
    public static Catch<TResult, TError> Failed<TResult, TError>(Exception error) => Catch<TResult, TError>.Failed(error);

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
    /// Creates a catch with the typed error case active, even when the error type is <see cref="Exception"/>.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <typeparam name="TError">The error type.</typeparam>
    /// <param name="error">The typed error.</param>
    /// <returns>The created catch.</returns>
    public static Catch<TResult, TError> FromError<TResult, TError>(TError error) => Catch<TResult, TError>.FromError(error);

    /// <summary>
    /// Gets the exception from the active case.
    /// </summary>
    /// <returns>The exception.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an exception.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public Exception GetException() =>
        IsT1 ? AsT1 : throw new InvalidOperationException("The active case does not contain an exception.");

    /// <summary>
    /// Try to get the error.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>A boolean indicating whether the error was present.</returns>
    public bool TryGetException([NotNullWhen(true)] out Exception? error)
    {
        TryPickT1(out error, out _);
        return error is not null;
    }

    /// <summary>
    /// Gets the payload if the success case is active.
    /// </summary>
    /// <param name="unit">The payload of the case, or the default value if inactive.</param>
    /// <returns>Whether the case is active.</returns>
    public bool TryGetSuccessCase([MaybeNullWhen(false)] out Unit unit)
    {
        unit = default;
        return IsSuccess;
    }

    /// <summary>
    /// Gets the payload if the exception case is active.
    /// </summary>
    /// <param name="exception">The payload of the case, or the default value if inactive.</param>
    /// <returns>Whether the case is active.</returns>
    public bool TryGetExceptionCase([MaybeNullWhen(false)] out Exception? exception) => TryPickT1(out exception, out _);

    /// <summary>
    /// Returns the result of applying the callback for the active case.
    /// </summary>
    /// <typeparam name="TMatch">The type returned by the callbacks.</typeparam>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <returns>The result of the active callback.</returns>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public TMatch MatchCase<TMatch>(Func<Unit, TMatch>? onSuccess, Func<Exception?, TMatch>? onException) =>
        Match(onSuccess is null ? null : _ => onSuccess(default), onException);

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void SwitchCase(Action<Unit>? onSuccess, Action<Exception?>? onException) =>
        Switch(onSuccess is null ? null : _ => onSuccess(default), onException);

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
}
