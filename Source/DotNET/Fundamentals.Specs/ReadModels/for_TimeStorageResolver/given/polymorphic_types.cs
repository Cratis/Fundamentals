// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Serialization;

namespace Cratis.ReadModels.for_TimeStorageResolver.given;

public class polymorphic_types : Specification
{
    protected ITypes _types;

    void Establish()
    {
        var types = new Mock<ITypes>();
        types.SetupGet(_ => _.All).Returns([typeof(string), typeof(TextShift), typeof(DateShift), typeof(DateWeekend)]);
        _types = types.Object;
    }

    protected interface IShift;

    [DerivedType("time-storage-date-shift")]
    protected class DateShift : IShift
    {
        public TimeOnly Starts { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    [DerivedType("time-storage-text-shift")]
    protected class TextShift : IShift
    {
        public TimeOnly Starts { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    protected class Day
    {
        public TimeOnly Opens { get; set; }
    }

    [DerivedType("time-storage-date-weekend")]
    protected class DateWeekend : Day
    {
        public TimeOnly OpensLate { get; set; }
    }
}
