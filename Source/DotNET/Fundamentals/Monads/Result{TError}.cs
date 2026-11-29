// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using OneOf;
using OneOf.Types;

namespace Cratis.Monads;

/// <summary>
/// Represents the result of trying an execution that returns success or a specific error.
/// </summary>
/// <typeparam name="TError">The type of the error.</typeparam>
public class Result<TError> : OneOfBase<None, TError>, IMonadValue
{
    /// <summary>
    /// Initializes an instance of the <see cref="Result{TResult}"/> class.
    /// </summary>
    /// <param name="input">The input.</param>
    Result(OneOf<None, TError> input)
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

    public static implicit operator Result<TError>(TError error) => Failed(error);

    public static explicit operator TError(Result<TError> obj) => obj.AsT1;

    /// <summary>
    /// Creates a failed <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Result<TError> Failed(TError error) => new(OneOf<None, TError>.FromT1(error));

    /// <summary>
    /// Creates a successful <see cref="Result{T}"/>.
    /// </summary>
    /// <returns>The created <see cref="Result{T}"/>.</returns>
    public static Result<TError> Success() => new(OneOf<None, TError>.FromT0(default));

    /// <summary>
    /// Gets the error from the active case.
    /// </summary>
    /// <returns>The error.</returns>
    /// <exception cref="InvalidOperationException">The active case does not contain an error.</exception>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Reading an inactive arm throws InvalidOperationException, so this is a method rather than a property.")]
    public TError GetError() =>
        IsT1 ? AsT1 : throw new InvalidOperationException("The active case does not contain an error.");

    /// <summary>
    /// Try to get the error.
    /// </summary>
    /// <param name="error">The optional error.</param>
    /// <returns>A boolean indicating whether the error was present.</returns>
    public bool TryGetError([NotNullWhen(true)] out TError? error) => TryPickT1(out error, out _);

    /// <summary>
    /// Creates a monad from a validated case index and payload.
    /// </summary>
    /// <param name="caseIndex">The zero-based case index.</param>
    /// <param name="value">The payload of the case.</param>
    /// <returns>The monad with the specified case active.</returns>
    internal static Result<TError> CreateCase(int caseIndex, object? value) =>
        caseIndex == 0 ? Success() : Failed((TError)value!);
}
