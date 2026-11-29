// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads.for_Catch;

public class when_creating_a_faulted_catch : Specification
{
    public static TheoryData<Func<Exception, IMonadValue>, int> Cases => new()
    {
        { Catch.Faulted, 1 },
        { Catch<int>.Faulted, 1 },
        { Catch.Faulted<int>, 1 },
        { Catch<int, string>.Faulted, 2 },
        { Catch.Faulted<int, string>, 2 },
        { Catch<int, Exception>.Faulted, 2 },
        { Catch.Faulted<int, Exception>, 2 },
    };

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_select_the_exception_case_even_if_another_case_can_hold_it(Func<Exception, IMonadValue> faulted, int index)
    {
        var exception = new InvalidOperationException("failure");
        var result = faulted(exception);

        result.CaseIndex.ShouldEqual(index);
        Assert.Same(exception, result.Value);
    }
}
