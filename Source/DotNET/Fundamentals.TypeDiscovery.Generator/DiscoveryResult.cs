// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Fundamentals.TypeDiscovery.Generator;

/// <summary>
/// Generated source together with the symbol-free ambiguity observations.
/// </summary>
/// <param name="source">The generated source text.</param>
/// <param name="ambiguities">Convention services omitted because several implementations compete.</param>
internal sealed class DiscoveryResult(string source, EquatableArray<ConventionAmbiguity> ambiguities) : IEquatable<DiscoveryResult>
{
    /// <summary>Gets the generated source text.</summary>
    public string Source { get; } = source;

    /// <summary>Gets the ambiguity observations.</summary>
    public EquatableArray<ConventionAmbiguity> Ambiguities { get; } = ambiguities;

    /// <inheritdoc/>
    public bool Equals(DiscoveryResult? other) => other is not null && Source == other.Source && Ambiguities.Equals(other.Ambiguities);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is DiscoveryResult other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Source.GetHashCode();
}
