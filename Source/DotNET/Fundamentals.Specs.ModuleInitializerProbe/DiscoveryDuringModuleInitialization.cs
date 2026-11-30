// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Cratis.Fundamentals.Specs.ModuleInitializerProbe;

internal static class DiscoveryDuringModuleInitialization
{
    [SuppressMessage("Usage", "CA2255", Justification = "This probe exercises discovery from a real module initializer.")]
    [ModuleInitializer]
    internal static void Initialize() => (AppDomain.CurrentDomain.GetData(nameof(DiscoveryDuringModuleInitialization)) as Action)?.Invoke();
}
