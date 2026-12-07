// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf;
using OneOf.Types;

namespace Cratis.Monads;

// Preserve the generator's nullable-oblivious signatures and parameter names for existing callers.
#nullable disable
#pragma warning disable SA1313 // Keep the generator's parameter names for named arguments.
#pragma warning disable IDE0290 // Mark only the legacy constructor obsolete.
#pragma warning disable CS0618 // The legacy conversions must continue to use the legacy constructor.
public partial class Option<TValue>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Option{TValue}"/> class from a OneOf value.
    /// </summary>
    /// <param name="_">The OneOf value.</param>
    [Obsolete("Use Option<TValue>.Some(value) or Option<TValue>.None() instead.")]
    public Option(OneOf<TValue, None> _)
        : base(_)
    {
    }

    /// <summary>
    /// Converts a value to a present option.
    /// </summary>
    /// <param name="_">The value.</param>
    /// <returns>The present option.</returns>
    public static implicit operator Option<TValue>(TValue _) => new(_);

    /// <summary>
    /// Converts an option to its present value.
    /// </summary>
    /// <param name="_">The option.</param>
    /// <returns>The value.</returns>
    public static explicit operator TValue(Option<TValue> _) => _.AsT0;

    /// <summary>
    /// Converts the OneOf absence marker to an empty option.
    /// </summary>
    /// <param name="_">The OneOf absence marker.</param>
    /// <returns>The empty option.</returns>
    [Obsolete("Use Option<TValue>.None() instead.")]
    public static implicit operator Option<TValue>(None _) => new(_);

    /// <summary>
    /// Converts an empty option to the OneOf absence marker.
    /// </summary>
    /// <param name="_">The option.</param>
    /// <returns>The OneOf absence marker.</returns>
    [Obsolete("Use TryGetNoneCase(out _) or MatchCase to handle the empty case instead.")]
    public static explicit operator None(Option<TValue> _) => _.AsT1;
}
#pragma warning restore CS0618, IDE0290, SA1313
