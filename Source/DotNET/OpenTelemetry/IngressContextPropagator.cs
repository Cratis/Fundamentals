// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace Cratis.OpenTelemetry;

/// <summary>
/// Filters extraction of ASP.NET Core request context, and suppresses injection when propagation is turned off.
/// </summary>
/// <param name="inner">The framework propagator.</param>
/// <param name="traceContext">Whether to extract trace identifiers and state.</param>
/// <param name="baggage">Whether to extract baggage.</param>
/// <param name="inject">Whether to inject context through the framework propagator.</param>
sealed class IngressContextPropagator(DistributedContextPropagator inner, bool traceContext, bool baggage, bool inject) : DistributedContextPropagator
{
    /// <inheritdoc/>
    public override IReadOnlyCollection<string> Fields => inject ? inner.Fields : [];

    /// <inheritdoc/>
    public override void Inject(Activity? activity, object? carrier, PropagatorSetterCallback? setter)
    {
        if (inject)
        {
            inner.Inject(activity, carrier, setter);
        }
    }

    /// <inheritdoc/>
    public override void ExtractTraceIdAndState(object? carrier, PropagatorGetterCallback? getter, out string? traceId, out string? traceState)
    {
        if (traceContext)
        {
            inner.ExtractTraceIdAndState(carrier, getter, out traceId, out traceState);
            return;
        }

        traceId = null;
        traceState = null;
    }

    /// <inheritdoc/>
    public override IEnumerable<KeyValuePair<string, string?>>? ExtractBaggage(object? carrier, PropagatorGetterCallback? getter) =>
        baggage ? inner.ExtractBaggage(carrier, getter) : null;
}
