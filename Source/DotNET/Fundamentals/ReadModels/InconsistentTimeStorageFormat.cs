// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.ReadModels;

/// <summary>
/// Exception that gets thrown when a type within a read model holds times in another <see cref="TimeStorageFormat"/> than the read model.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="InconsistentTimeStorageFormat"/> class.
/// </remarks>
/// <param name="readModelType">Type of the read model.</param>
/// <param name="readModelFormat">The <see cref="TimeStorageFormat"/> of the read model.</param>
/// <param name="declaringType">Type within the read model that declares the property holding times.</param>
/// <param name="propertyName">Name of the property holding times.</param>
/// <param name="declaringTypeFormat">The <see cref="TimeStorageFormat"/> of the type that declares the property.</param>
public class InconsistentTimeStorageFormat(
    Type readModelType,
    TimeStorageFormat readModelFormat,
    Type declaringType,
    string propertyName,
    TimeStorageFormat declaringTypeFormat)
    : Exception($"Read model '{readModelType}' stores times as '{readModelFormat}', but the property '{propertyName}' declared by '{declaringType}' stores times as '{declaringTypeFormat}'. Every type that holds times in a read model must have the same format - adorn them with the same [TimeStorage].");
