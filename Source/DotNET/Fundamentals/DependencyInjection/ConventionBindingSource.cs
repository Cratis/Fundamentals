// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.DependencyInjection;

/// <summary>
/// Represents which discovery path produced a <see cref="ConventionBindingDecision"/>.
/// </summary>
public enum ConventionBindingSource
{
    /// <summary>
    /// The decision came from generated or hand-written convention providers.
    /// </summary>
    Generated = 0,

    /// <summary>
    /// The decision came from the reflection fallback.
    /// </summary>
    Reflection = 1
}
