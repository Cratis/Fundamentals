// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.DependencyInjection;

/// <summary>
/// Represents the outcome of a <see cref="ConventionBindingDecision"/>.
/// </summary>
public enum ConventionBindingReason
{
    /// <summary>
    /// The binding was added to the service collection.
    /// </summary>
    Registered = 0,

    /// <summary>
    /// The service type was already registered, so the binding was skipped.
    /// </summary>
    ExistingRegistration = 1,

    /// <summary>
    /// The implementation is abstract, so the binding was skipped.
    /// </summary>
    AbstractSkipped = 2,

    /// <summary>
    /// More than one implementation competes for the convention service, so none was bound.
    /// </summary>
    Ambiguous = 3
}
