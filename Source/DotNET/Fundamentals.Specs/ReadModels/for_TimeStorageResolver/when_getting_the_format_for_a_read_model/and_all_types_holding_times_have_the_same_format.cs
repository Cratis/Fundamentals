// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.ReadModels.for_TimeStorageResolver.when_getting_the_format_for_a_read_model;

public class and_all_types_holding_times_have_the_same_format : given.polymorphic_types
{
    [Theory]
    [InlineData(typeof(TextAllThrough), TimeStorageFormat.Text)]
    [InlineData(typeof(TextWithoutTimes), TimeStorageFormat.Text)]
    [InlineData(typeof(TextNestingItself<TimeOnly>), TimeStorageFormat.Text)]
    [InlineData(typeof(DateWithOverriddenDate), TimeStorageFormat.Date)]
    [InlineData(typeof(DateWithTextTypeWithoutTimes), TimeStorageFormat.Date)]
    void should_use_the_format_declared_on_the_read_model(Type readModel, TimeStorageFormat expected) =>
        TimeStorageResolver.GetFormatForReadModel(readModel, _types).ShouldEqual(expected);

    [Fact] void should_not_check_derived_types_without_knowing_them() =>
        TimeStorageResolver.GetFormatForReadModel(typeof(TextWithShift)).ShouldEqual(TimeStorageFormat.Text);

    class WithoutTimes
    {
        public string Name { get; set; } = string.Empty;
        public DateTime Created { get; set; }
        public TextWithoutTimes? Parent { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextWithoutTimes
    {
        public WithoutTimes? Child { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    abstract class TextBase
    {
        public virtual TimeOnly Opens { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    struct TextStruct
    {
        public StartTime? Starts { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextAllThrough : TextBase
    {
        public TimeOnly? Closes { get; set; }
        public TimeOnly[] Pauses { get; set; } = [];
        public TextStruct? Struct { get; set; }
        public WithoutTimes? WithoutTimes { get; set; }
        public OverridingText? Overriding { get; set; }
        public Dictionary<string, List<TextAllThrough>> Children { get; set; } = [];
    }

    class OverridingText : TextBase
    {
        public override TimeOnly Opens { get; set; }
    }

    class DateBase
    {
        public virtual TimeOnly Opens { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextOverridingDate : DateBase
    {
        public override TimeOnly Opens { get; set; }
    }

    class DateWithOverriddenDate
    {
        public TextOverridingDate? Nested { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextNestingItself<T>
    {
        public T? Value { get; set; }
        public TextNestingItself<List<T>>? Next { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextWithShift
    {
        public IShift? Shift { get; set; }
    }

    class DateWithTextTypeWithoutTimes
    {
        public TimeOnly Opens { get; set; }
        public TextWithoutTimes? Nested { get; set; }
    }

    record StartTime(TimeOnly Value) : ConceptAs<TimeOnly>(Value);
}
