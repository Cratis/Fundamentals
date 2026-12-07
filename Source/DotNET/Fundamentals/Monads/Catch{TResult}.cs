// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using OneOf;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that can return a result or potentially produce an <see cref="Exception"/>.
/// </summary>
/// <typeparam name="TResult">The result type.</typeparam>
public class Catch<TResult> : OneOfBase<TResult, Exception>, IMonadValue
{
    Catch(OneOf<TResult, Exception> input)
        : base(input)
    {
    }

    /// <summary>
    /// Gets a value indicating whether the execution was successful, meaning it has a result.
    /// </summary>
    public bool IsSuccess => IsT0;

    /// <inheritdoc/>
    [SuppressMessage("Design", "CA1033:Interface methods should be callable by child types", Justification = "IMonadValue is infrastructure-only and deliberately explicit. The type becomes sealed in Fundamentals 8 (Cratis/Fundamentals#1294).")]
    int IMonadValue.CaseIndex => Index;

    /// <inheritdoc/>
    object? IMonadValue.Value => Value;

    public static implicit operator Catch<TResult>(TResult value) => Success(value);
    public static implicit operator Catch<TResult>(Exception error) => Failed(error);
    public static explicit operator Exception(Catch<TResult> obj) => obj.AsT1;
    public static explicit operator TResult(Catch<TResult> obj) => obj.AsT0;

    /// <summary>
    /// Creates a failed <see cref="Catch{T}"/>.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Catch<TResult> Failed(Exception error) => new(OneOf<TResult, Exception>.FromT1(error));

    /// <summary>
    /// Creates a successful <see cref="Catch{T}"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Catch<TResult> Success(TResult value) => new(OneOf<TResult, Exception>.FromT0(value));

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
        IsT0 ? AsT0 : throw new InvalidOperationException("The active case does not contain a result.");

    /// <summary>
    /// Gets the exception from the active case.
    /// </summary>
    /// <returns>The exception.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an exception.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public Exception GetException() =>
        IsT1 ? AsT1 : throw new InvalidOperationException("The active case does not contain an exception.");

    /// <summary>
    /// Try to get the result <typeparamref name="TResult"/>.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <returns>A boolean indicating whether the result was present.</returns>
    public bool TryGetResult([NotNullWhen(true)] out TResult result) => TryPickT0(out result, out _);

    /// <summary>
    /// Try to get the error.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>A boolean indicating whether the error was present.</returns>
    public bool TryGetException([NotNullWhen(true)] out Exception? error) => TryPickT1(out error, out _);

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
    /// Gets the payload if the success case is active.
    /// </summary>
    /// <param name="result">The payload of the case, or the default value if inactive.</param>
    /// <returns>Whether the case is active.</returns>
    public bool TryGetResultCase([MaybeNullWhen(false)] out TResult result) => TryPickT0(out result, out _);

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
    public TMatch MatchCase<TMatch>(Func<TResult, TMatch>? onSuccess, Func<Exception?, TMatch>? onException) =>
        Match(onSuccess, onException);

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onException">The callback for the exception case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void SwitchCase(Action<TResult>? onSuccess, Action<Exception?>? onException) =>
        Switch(onSuccess, onException);

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Catch<TResult> CreateCase(int caseIndex, object? value) =>
        caseIndex == 0 ? Success((TResult)value!) : Faulted((Exception)value!);
}
