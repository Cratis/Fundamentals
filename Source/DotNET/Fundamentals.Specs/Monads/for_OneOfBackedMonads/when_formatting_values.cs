// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_OneOfBackedMonads;

public class when_formatting_values : Specification
{
    public static TheoryData<object, string> Cases
    {
        get
        {
            var exception = new InvalidOperationException("failure");
            var exceptionText = $"System.Exception: {exception}";
            const string NoneText = "Cratis.Monads.Unit: Cratis.Monads.Unit";
            return new()
            {
                { Result<string>.Success(), NoneText },
                { Result<string>.Failed("error"), "System.String: error" },
                { Result<int, string>.Success(42), "System.Int32: 42" },
                { Result<int, string>.Failed("error"), "System.String: error" },
                { (Option<int>)42, "System.Int32: 42" },
                { Option<int>.None(), NoneText },
                { Catch.Success(), NoneText },
                { Catch.Failed(exception), exceptionText },
                { Catch<int>.Success(42), "System.Int32: 42" },
                { Catch<int>.Failed(exception), exceptionText },
                { Catch<int, string>.Success(42), "System.Int32: 42" },
                { Catch<int, string>.Failed("error"), "System.String: error" },
                { Catch<int, string>.Faulted(exception), exceptionText },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_format_the_declared_case_type_and_payload(object value, string expected) => value.ToString().ShouldEqual(expected);
}
