// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Monads;

public class when_dispatching_a_named_case : Specification
{
    public static TheoryData<Func<object?>, Action<Action<object?>>, object?> Cases
    {
        get
        {
            var exception = new InvalidOperationException();
            var absent = Option<int>.None();
            var present = Option<int>.Some(42);
            var result = Result<string>.Success();
            var resultError = Result<int, string>.Failed("typed error");
            var caught = Catch.Success();
            var caughtResult = Catch<int>.Success(42);
            var caughtError = Catch<int, Exception>.FromError(exception);
            var caughtException = Catch<int, Exception>.Faulted(exception);
            return new()
            {
                {
                    () => absent.MatchCase<object>(onSome: null, onNone: value => value),
                    record => absent.SwitchCase(onSome: null, onNone: value => record(value)),
                    default(Unit)
                },
                {
                    () => present.MatchCase<object>(onSome: value => value, onNone: null),
                    record => present.SwitchCase(onSome: value => record(value), onNone: null),
                    42
                },
                {
                    () => result.MatchCase<object>(onSuccess: value => value, onError: null),
                    record => result.SwitchCase(onSuccess: value => record(value), onError: null),
                    default(Unit)
                },
                {
                    () => resultError.MatchCase<object>(onSuccess: null, onError: value => value),
                    record => resultError.SwitchCase(onSuccess: null, onError: record),
                    "typed error"
                },
                {
                    () => caught.MatchCase<object>(onSuccess: value => value, onException: null),
                    record => caught.SwitchCase(onSuccess: value => record(value), onException: null),
                    default(Unit)
                },
                {
                    () => caughtResult.MatchCase<object>(onSuccess: value => value, onException: null),
                    record => caughtResult.SwitchCase(onSuccess: value => record(value), onException: null),
                    42
                },
                {
                    () => caughtError.MatchCase<object>(onSuccess: null, onError: value => value, onException: null),
                    record => caughtError.SwitchCase(onSuccess: null, onError: record, onException: null),
                    exception
                },
                {
                    () => caughtException.MatchCase<object?>(onSuccess: null, onError: null, onException: value => value),
                    record => caughtException.SwitchCase(onSuccess: null, onError: null, onException: record),
                    exception
                },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Cases), DisableDiscoveryEnumeration = true)]
    void should_dispatch_only_the_active_case(Func<object?> match, Action<Action<object?>> dispatch, object? payload)
    {
        match().ShouldEqual(payload);
        var calls = new List<object?>();
        dispatch(calls.Add);
        Assert.Single(calls).ShouldEqual(payload);
    }

    [Fact]
    void should_keep_the_legacy_match_and_switch_named_arguments()
    {
        var absent = Option<int>.None();
        absent.Match<object>(f0: value => value, f1: none => none).ShouldEqual(default(OneOf.Types.None));
        var sawNone = false;
        absent.Switch(f0: _ => Assert.Fail("The present case is not active."), f1: _ => sawNone = true);
        sawNone.ShouldBeTrue();
    }

    [Fact]
    void should_reject_a_missing_active_callback()
    {
        var none = Option<int>.None();
        Assert.Throws<InvalidOperationException>(() => none.MatchCase(onSome: value => value, onNone: null));
        Assert.Throws<InvalidOperationException>(() => none.SwitchCase(onSome: _ => { }, onNone: null));
    }
}
