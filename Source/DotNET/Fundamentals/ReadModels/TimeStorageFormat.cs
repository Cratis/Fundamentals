// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.ReadModels;

/// <summary>
/// Represents how <see cref="TimeOnly"/> values are stored for a read model in MongoDB.
/// </summary>
public enum TimeStorageFormat
{
    /// <summary>
    /// Times are stored as a MongoDB date, which keeps milliseconds and drops the smaller digits.
    /// </summary>
    Date = 0,

    /// <summary>
    /// Times are stored as text in the format <c language="text">HH:mm:ss.fffffff</c>, which keeps every digit and sorts in time order.
    /// </summary>
    Text = 1
}
