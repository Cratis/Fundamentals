// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.DependencyInjection;

namespace Cratis.DependencyInjection;

/// <summary>
/// Describes a decision taken while adding bindings by convention.
/// </summary>
/// <remarks>
/// Decisions are observational and cover only the decisions actually reached at runtime. Generated discovery
/// does not report candidates omitted at build time, and hand-written providers may report fewer decisions.
/// Types excluded with <see cref="IgnoreConventionAttribute"/> are never reported. The list is not a complete report.
/// </remarks>
/// <param name="service">Assembly qualified identity of the service type.</param>
/// <param name="implementations">Assembly qualified identities of the implementations observed, in observation order.</param>
/// <param name="lifetime">Lifetime attempted, or null when none was selected.</param>
/// <param name="source">Discovery path that produced the decision.</param>
/// <param name="reason">Outcome of the decision.</param>
public class ConventionBindingDecision(
    string service,
    IReadOnlyList<string> implementations,
    ServiceLifetime? lifetime,
    ConventionBindingSource source,
    ConventionBindingReason reason)
{
    /// <summary>
    /// Gets the assembly qualified identity of the service type.
    /// </summary>
    public string Service { get; } = service;

    /// <summary>
    /// Gets the assembly qualified identities of the implementations observed.
    /// </summary>
    public IReadOnlyList<string> Implementations { get; } = implementations;

    /// <summary>
    /// Gets the lifetime attempted, or null when none was selected (ambiguity).
    /// </summary>
    public ServiceLifetime? Lifetime { get; } = lifetime;

    /// <summary>
    /// Gets the discovery path that produced the decision.
    /// </summary>
    public ConventionBindingSource Source { get; } = source;

    /// <summary>
    /// Gets the outcome of the decision.
    /// </summary>
    public ConventionBindingReason Reason { get; } = reason;
}
