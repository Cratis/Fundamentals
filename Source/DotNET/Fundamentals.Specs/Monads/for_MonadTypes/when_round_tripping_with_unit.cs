// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OneOf.Types;

namespace Cratis.Monads.for_MonadTypes;

public class when_round_tripping_with_unit : Specification
{
    public static TheoryData<IMonadValue, Type, object?> Cases => new()
    {
        { Catch.Success(), typeof(Unit), default(Unit) },
        { Result<string>.Success(), typeof(Unit), default(Unit) },
        { Option<int>.None(), typeof(Unit), default(Unit) },
        { Option<None>.Some(default), typeof(None), default(None) },
        { Option<string?>.Some(null), typeof(string), null },
        { Result<Unit, string>.Success(default), typeof(Unit), default(Unit) },
    };

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_translate_only_the_synthetic_cases(IMonadValue original, Type caseType, object? payload)
    {
        var monadType = original.GetType();
        MonadTypes.GetCaseTypesWithUnit(monadType)[original.CaseIndex].ShouldEqual(caseType);
        var value = MonadTypes.GetCaseValueWithUnit(original);
        value.ShouldEqual(payload);
        MonadTypes.CreateWithUnit(monadType, original.CaseIndex, value).ShouldEqual(original);
    }

    [Theory]
    [InlineData(typeof(Catch), 0)]
    [InlineData(typeof(Result<string>), 0)]
    [InlineData(typeof(Option<int>), 1)]
    void should_reject_the_legacy_empty_marker_in_the_unit_api(Type monadType, int caseIndex) =>
        Assert.Throws<ArgumentException>("value", () => MonadTypes.CreateWithUnit(monadType, caseIndex, default(None)));
}
