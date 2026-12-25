// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.ReadModels;

/// <summary>
/// Attribute that declares how the <see cref="TimeOnly"/> values of a read model are stored in MongoDB.
/// </summary>
/// <remarks>
/// <para>
/// The attribute only declares the format. It has no effect until the libraries that store and query the read model support it.
/// It applies to MongoDB only; other databases ignore it.
/// A type without the attribute uses <see cref="TimeStorageFormat.Date"/>.
/// </para>
/// <para>
/// Choose the format when you create the read model and never change it afterwards. Values that are already stored are not converted,
/// so filters and sorting would miss them. To get another format, add a new read model with its own name.
/// </para>
/// <para>
/// The attribute is not inherited. Declare it on base types and nested types that hold times as well.
/// </para>
/// <para>
/// Use <see cref="TimeStorageResolver"/> to get the format that applies to a property or a read model. It refuses a read model
/// where the types that hold times have different formats.
/// </para>
/// </remarks>
/// <param name="format">The <see cref="TimeStorageFormat"/> to store times in.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class TimeStorageAttribute(TimeStorageFormat format) : Attribute
{
    /// <summary>
    /// Gets the format times are stored in.
    /// </summary>
    public TimeStorageFormat Format { get; } = format;
}
