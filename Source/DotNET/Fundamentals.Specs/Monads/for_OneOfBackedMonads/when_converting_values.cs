// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf.Types;

namespace Cratis.Monads.for_OneOfBackedMonads;

public class when_converting_values : Specification
{
    public static TheoryData<object, object, object, object> Cases
    {
        get
        {
            var exception = new InvalidOperationException("failure");
            return new()
            {
                { (Result<string>)"error", Result.Failed("error"), (string)(Result<string>)"error", "error" },
                { (Result<int, string>)42, Result.Success<int, string>(42), (int)(Result<int, string>)42, 42 },
                { (Result<int, string>)"error", Result.Failed<int, string>("error"), (string)(Result<int, string>)"error", "error" },
                { (Option<int>)42, new Option<int>(OneOf.OneOf<int, None>.FromT0(42)), (int)(Option<int>)42, 42 },
                { (Option<int>)default(None), Option<int>.None(), (None)Option<int>.None(), default(None) },
                { (Catch)exception, Catch.Failed(exception), (Exception)(Catch)exception, exception },
                { (Catch<int>)42, Catch.Success(42), (int)(Catch<int>)42, 42 },
                { (Catch<int>)exception, Catch.Failed<int>(exception), (Exception)(Catch<int>)exception, exception },
                { (Catch<int, string>)42, Catch.Success<int, string>(42), (int)(Catch<int, string>)42, 42 },
                { (Catch<int, string>)"error", Catch.Failed<int, string>("error"), (string)(Catch<int, string>)"error", "error" },
                { (Catch<int, string>)exception, Catch.Failed<int, string>(exception), (Exception)(Catch<int, string>)exception, exception },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_select_the_same_case_as_the_factory_and_extract_its_payload(object converted, object created, object extracted, object payload)
    {
        converted.Equals(created).ShouldBeTrue();
        extracted.ShouldEqual(payload);
    }
}
