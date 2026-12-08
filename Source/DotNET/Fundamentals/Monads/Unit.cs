// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads;

/// <summary>
/// Represents a monad case that does not carry a payload.
/// </summary>
public readonly record struct Unit
{
    /// <inheritdoc/>
    public override string ToString() => typeof(Unit).FullName!;
}
