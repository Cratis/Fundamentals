// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.ReadModels.for_TimeStorageResolver;

public class when_getting_the_format_for_a_property : Specification
{
    [Theory]
    [InlineData(typeof(TextBase), nameof(TextBase.Opens), TimeStorageFormat.Text)]
    [InlineData(typeof(DateOnText), nameof(DateOnText.Closes), TimeStorageFormat.Date)]
    [InlineData(typeof(DateOnText), nameof(TextBase.Opens), TimeStorageFormat.Text)]
    [InlineData(typeof(DateOnText), nameof(TextBase.Pauses), TimeStorageFormat.Text)]
    [InlineData(typeof(TextOnDate), nameof(DateBase<>.Pauses), TimeStorageFormat.Date)]
    [InlineData(typeof(TextOnTextOnDate), nameof(DateBase<>.Pauses), TimeStorageFormat.Date)]
    void should_use_the_type_that_first_declares_it(Type type, string property, TimeStorageFormat expected) =>
        TimeStorageResolver.GetFormatForProperty(type.GetProperty(property)!).ShouldEqual(expected);

    [TimeStorage(TimeStorageFormat.Text)]
    class TextBase
    {
        public TimeOnly Opens { get; set; }
        public virtual TimeOnly Pauses { get; set; }
    }

    class DateOnText : TextBase
    {
        public TimeOnly Closes { get; set; }
        public override TimeOnly Pauses { get; set; }
    }

    abstract class DateBase<T>
    {
        public abstract T Pauses { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextOnDate : DateBase<TimeOnly>
    {
        public override TimeOnly Pauses { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextOnTextOnDate : TextOnDate
    {
        public override TimeOnly Pauses { get; set; }
    }
}
