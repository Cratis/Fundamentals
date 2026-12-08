// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads;

/// <summary>
/// Provides access to the active case and its payload without knowing the monad's type arguments.
/// </summary>
public interface IMonadValue
{
    /// <summary>
    /// Gets the zero-based index of the active case.
    /// </summary>
    int CaseIndex { get; }

    /// <summary>
    /// Gets the payload of the active case, including the marker used for an empty case.
    /// </summary>
    /// <remarks>
    /// Existing OneOf-backed monads retain their original empty marker here. Use
    /// <see cref="MonadTypes.GetCaseValueWithUnit"/> to read synthetic empty cases as <see cref="Unit"/>.
    /// </remarks>
    object? Value { get; }
}
