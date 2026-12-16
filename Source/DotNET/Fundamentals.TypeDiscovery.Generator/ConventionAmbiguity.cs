// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Fundamentals.TypeDiscovery.Generator;

/// <summary>
/// A convention service omitted because several implementations compete for it.
/// </summary>
/// <param name="service">Service expression.</param>
/// <param name="implementations">Ordered competing implementation expressions.</param>
internal sealed class ConventionAmbiguity(string service, EquatableArray<string> implementations) : IEquatable<ConventionAmbiguity>
{
    /// <summary>Gets the service expression.</summary>
    public string Service { get; } = service;

    /// <summary>Gets the ordered competing implementation expressions.</summary>
    public EquatableArray<string> Implementations { get; } = implementations;

    /// <inheritdoc/>
    public bool Equals(ConventionAmbiguity? other) => other is not null && Service == other.Service && Implementations.Equals(other.Implementations);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ConventionAmbiguity other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Service.GetHashCode();
}
