// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_OneOfBackedMonads;

public class when_comparing_values : Specification
{
    public static TheoryData<object, object> MatchingCases
    {
        get
        {
            var exception = new InvalidOperationException("failure");
            return new()
            {
                { Result<string>.Success(), Result<string>.Success() },
                { Result<string>.Failed("error"), Result<string>.Failed("error") },
                { Result<int, string>.Success(42), Result<int, string>.Success(42) },
                { Result<int, string>.Failed("error"), Result<int, string>.Failed("error") },
                { (Option<int>)42, (Option<int>)42 },
                { Option<int>.None(), Option<int>.None() },
                { Catch.Success(), Catch.Success() },
                { Catch.Failed(exception), Catch.Failed(exception) },
                { Catch<int>.Success(42), Catch<int>.Success(42) },
                { Catch<int>.Failed(exception), Catch<int>.Failed(exception) },
                { Catch<int, string>.Success(42), Catch<int, string>.Success(42) },
                { Catch<int, string>.Failed("error"), Catch<int, string>.Failed("error") },
                { Catch<int, string>.Failed(exception), Catch<int, string>.Failed(exception) },
            };
        }
    }

    public static TheoryData<object, object> NonMatchingCases => new()
    {
        { Result<string>.Failed("first"), Result<string>.Failed("second") },
        { Result<int, int>.Success(42), Result<int, int>.Failed(42) },
        { (Option<int>)42, (Option<int>)43 },
        { Catch.Success(), Catch.Failed(new InvalidOperationException()) },
        { Catch<int>.Success(42), Catch<int>.Success(43) },
        { Catch<int, string>.Failed("first"), Catch<int, string>.Failed("second") },
        { Catch<int, string>.Failed(new InvalidOperationException()), Catch<int, string>.Failed(new InvalidOperationException()) },
    };

    [Theory]
    [MemberData(nameof(MatchingCases), DisableDiscoveryEnumeration = true)]
    void should_compare_and_hash_equally_for_matching_cases(object left, object right)
    {
        left.Equals(right).ShouldBeTrue();
        left.GetHashCode().ShouldEqual(right.GetHashCode());
    }

    [Theory]
    [MemberData(nameof(NonMatchingCases), DisableDiscoveryEnumeration = true)]
    void should_not_be_equal_for_a_different_case_or_value(object left, object right) => left.Equals(right).ShouldBeFalse();
}
