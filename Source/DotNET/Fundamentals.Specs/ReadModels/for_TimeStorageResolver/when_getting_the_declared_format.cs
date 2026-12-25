// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.ReadModels.for_TimeStorageResolver;

public class when_getting_the_declared_format : Specification
{
    [Theory]
    [InlineData(typeof(Undeclared), TimeStorageFormat.Date)]
    [InlineData(typeof(DeclaredAsDate), TimeStorageFormat.Date)]
    [InlineData(typeof(DeclaredAsText), TimeStorageFormat.Text)]
    [InlineData(typeof(DerivedFromText), TimeStorageFormat.Date)]
    [InlineData(typeof(TextStruct), TimeStorageFormat.Text)]
    [InlineData(typeof(TextGeneric<>), TimeStorageFormat.Text)]
    [InlineData(typeof(TextGeneric<TimeOnly>), TimeStorageFormat.Text)]
    void should_only_use_the_attribute_on_the_type_itself(Type type, TimeStorageFormat expected) =>
        TimeStorageResolver.GetDeclaredFormat(type).ShouldEqual(expected);

    class Undeclared;

    [TimeStorage(TimeStorageFormat.Date)]
    class DeclaredAsDate;

    [TimeStorage(TimeStorageFormat.Text)]
    class DeclaredAsText;

    class DerivedFromText : DeclaredAsText;

    [TimeStorage(TimeStorageFormat.Text)]
    struct TextStruct;

    [TimeStorage(TimeStorageFormat.Text)]
    class TextGeneric<T>
    {
        public T? Value { get; set; }
    }
}
