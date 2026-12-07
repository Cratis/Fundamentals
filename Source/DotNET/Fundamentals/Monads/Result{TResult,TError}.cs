// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using OneOf;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that can return a result or an error.
/// </summary>
/// <typeparam name="TResult">The result type.</typeparam>
/// <typeparam name="TError">The error type.</typeparam>
public class Result<TResult, TError> : OneOfBase<TResult, TError>, IMonadValue
{
    /// <summary>
    /// Initializes an instance of the <see cref="Result{TResult, TError}"/> class.
    /// </summary>
    /// <param name="input">The input.</param>
    Result(OneOf<TResult, TError> input)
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

    public static implicit operator Result<TResult, TError>(TResult value) => Success(value);
    public static implicit operator Result<TResult, TError>(TError error) => Failed(error);

    public static explicit operator TResult(Result<TResult, TError> obj) => obj.AsT0;
    public static explicit operator TError(Result<TResult, TError> obj) => obj.AsT1;

    /// <summary>
    /// Creates a failed <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Result<TResult, TError> Failed(TError error) => new(OneOf<TResult, TError>.FromT1(error));

    /// <summary>
    /// Creates a successful <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Result<TResult, TError> Success(TResult value) => new(OneOf<TResult, TError>.FromT0(value));

    /// <summary>
    /// Gets the result from the active case.
    /// </summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain a result.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TResult GetResult() =>
        IsT0 ? AsT0 : throw new InvalidOperationException("The active case does not contain a result.");

    /// <summary>
    /// Gets the error from the active case.
    /// </summary>
    /// <returns>The error.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an error.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TError GetError() =>
        IsT1 ? AsT1 : throw new InvalidOperationException("The active case does not contain an error.");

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
    public bool TryGetError([NotNullWhen(true)] out TError error) => TryPickT1(out error, out _);

    /// <summary>
    /// Gets the payload if the success case is active.
    /// </summary>
    /// <param name="result">The payload of the case, or the default value if inactive.</param>
    /// <returns>Whether the case is active.</returns>
    public bool TryGetResultCase([MaybeNullWhen(false)] out TResult result) => TryPickT0(out result, out _);

    /// <summary>
    /// Gets the payload if the error case is active.
    /// </summary>
    /// <param name="error">The payload of the case, or the default value if inactive.</param>
    /// <returns>Whether the case is active.</returns>
    public bool TryGetErrorCase([MaybeNullWhen(false)] out TError error) => TryPickT1(out error, out _);

    /// <summary>
    /// Returns the result of applying the callback for the active case.
    /// </summary>
    /// <typeparam name="TMatch">The type returned by the callbacks.</typeparam>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onError">The callback for the error case.</param>
    /// <returns>The result of the active callback.</returns>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public TMatch MatchCase<TMatch>(Func<TResult, TMatch>? onSuccess, Func<TError, TMatch>? onError) =>
        Match(onSuccess, onError);

    /// <summary>
    /// Invokes the callback for the active case.
    /// </summary>
    /// <param name="onSuccess">The callback for the success case.</param>
    /// <param name="onError">The callback for the error case.</param>
    /// <exception cref="InvalidOperationException">The active callback is null.</exception>
    public void SwitchCase(Action<TResult>? onSuccess, Action<TError>? onError) =>
        Switch(onSuccess, onError);

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Result<TResult, TError> CreateCase(int caseIndex, object? value) =>
        caseIndex == 0 ? Success((TResult)value!) : Failed((TError)value!);
}
