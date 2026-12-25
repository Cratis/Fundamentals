// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.ReadModels.for_TimeStorageResolver.when_getting_the_format_for_a_read_model;

public class and_a_type_holds_times_in_another_format : given.polymorphic_types
{
    [Theory]
    [InlineData(typeof(TextOnDateBase), typeof(DateBase), nameof(DateBase.Opens))]
    [InlineData(typeof(TextOverridingDateBase), typeof(DateBase), nameof(DateBase.Opens))]
    [InlineData(typeof(TextWith<DateNested>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<TextWith<DateNested>>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<DateStruct?>), typeof(DateStruct), nameof(DateStruct.Closes))]
    [InlineData(typeof(TextWith<List<DateNested>>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<DateNested[][]>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<IEnumerable<IEnumerable<DateNested>>>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<Dictionary<string, DateNested>>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<Dictionary<DateNested, string>>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<OwnCollection>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<DateWith<TimeOnly>>), typeof(DateWith<TimeOnly>), "Value")]
    [InlineData(typeof(TextWith<DateWith<TimeOnly?>>), typeof(DateWith<TimeOnly?>), "Value")]
    [InlineData(typeof(TextWith<DateWith<StartTime>>), typeof(DateWith<StartTime>), "Value")]
    [InlineData(typeof(TextWith<DateWith<TimeOnly[]>>), typeof(DateWith<TimeOnly[]>), "Value")]
    [InlineData(typeof(TextWith<DateWith<Dictionary<TimeOnly, string>>>), typeof(DateWith<Dictionary<TimeOnly, string>>), "Value")]
    [InlineData(typeof(TextWith<DateField>), typeof(DateField), nameof(DateField.Closes))]
    [InlineData(typeof(TextWith<DateRecursive>), typeof(DateRecursive), nameof(DateRecursive.Closes))]
    [InlineData(typeof(TextWith<DateComputed>), typeof(DateComputed), nameof(DateComputed.Closes))]
    [InlineData(typeof(TextWith<List<TextWith<Dictionary<string, TextWith<List<TextWith<DateNested[]>>>>>>>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextDeepening<TimeOnly>), typeof(DateNested), nameof(DateNested.Closes))]
    [InlineData(typeof(TextWith<IShift>), typeof(DateShift), nameof(DateShift.Starts))]
    [InlineData(typeof(TextWith<List<Day>>), typeof(DateWeekend), nameof(DateWeekend.OpensLate))]
    [InlineData(typeof(Day), typeof(DateWeekend), nameof(DateWeekend.OpensLate))]
    void should_refuse_a_text_read_model(Type readModel, Type type, string property) =>
        ShouldRefuse(readModel, TimeStorageFormat.Text, type, property, TimeStorageFormat.Date);

    [Theory]
    [InlineData(typeof(DateWith<TextNested>), typeof(TextNested), nameof(TextNested.Closes))]
    [InlineData(typeof(DateOnTextBase), typeof(TextNested), nameof(TextNested.Closes))]
    [InlineData(typeof(DateWith<IShift>), typeof(TextShift), nameof(TextShift.Starts))]
    [InlineData(typeof(DateWithSeveral), typeof(TextAlsoNested), nameof(TextAlsoNested.Ends))]
    void should_refuse_a_date_read_model(Type readModel, Type type, string property) =>
        ShouldRefuse(readModel, TimeStorageFormat.Date, type, property, TimeStorageFormat.Text);

    void ShouldRefuse(Type readModel, TimeStorageFormat format, Type type, string property, TimeStorageFormat typeFormat)
    {
        var exception = Catch.Exception<InconsistentTimeStorageFormat>(() => TimeStorageResolver.GetFormatForReadModel(readModel, _types));
        exception.Message.ShouldEqual(new InconsistentTimeStorageFormat(readModel, format, type, property, typeFormat).Message);
    }

    class DateBase
    {
        public virtual TimeOnly Opens { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextOnDateBase : DateBase;

    [TimeStorage(TimeStorageFormat.Text)]
    class TextOverridingDateBase : DateBase
    {
        public override TimeOnly Opens { get; set; }
    }

    class DateNested
    {
        public TimeOnly Closes { get; set; }
    }

    struct DateStruct
    {
        public TimeOnly Closes { get; set; }
    }

    class DateField
    {
#pragma warning disable CS0649, SA1401 // The field is only read through reflection.
        public TimeOnly Closes;
#pragma warning restore CS0649, SA1401
    }

    class DateRecursive
    {
        public DateRecursive? Child { get; set; }
        public TimeOnly Closes { get; set; }
    }

    class DateComputed
    {
        public DateTime Closed { get; set; }
        public TimeOnly Closes => TimeOnly.FromDateTime(Closed);
    }

    class OwnCollection : List<DateNested>;

    [TimeStorage(TimeStorageFormat.Text)]
    class TextNested
    {
        public TimeOnly Closes { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextAlsoNested
    {
        public TimeOnly Starts { get; set; }
        public TimeOnly Ends { get; set; }
    }

    class DateOnTextBase : TextNested;

    class DateWithSeveral
    {
        public TextNested? Second { get; set; }
        public TextAlsoNested? First { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextWith<T>
    {
        public T? Value { get; set; }
    }

    [TimeStorage(TimeStorageFormat.Text)]
    class TextDeepening<T>
    {
        public T? Value { get; set; }
        public TextDeepening<List<T>>? InList { get; set; }
        public TextDeepening<T[]>? InArray { get; set; }
        public TextDeepening<HashSet<T>>? InSet { get; set; }
        public TextDeepening<Queue<T>>? InQueue { get; set; }
        public TextDeepening<Stack<T>>? InStack { get; set; }
        public TextDeepening<Tuple<T, T>>? InTuple { get; set; }
        public TextDeepening<TextDeepening<T>>? InItself { get; set; }
        public TextWith<TextWith<DateNested>>? Nested { get; set; }
    }

    class DateWith<T>
    {
        public T? Value { get; set; }
    }

    record StartTime(TimeOnly Value) : ConceptAs<TimeOnly>(Value);
}
