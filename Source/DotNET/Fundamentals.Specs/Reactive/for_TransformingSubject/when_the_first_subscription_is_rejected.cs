// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Reactive.for_TransformingSubject;

public class when_the_first_subscription_is_rejected : Specification
{
    readonly List<int> _received = [];
    Exception _failure;
    int _connections;

    void Because()
    {
        using var subject = TransformingSubject<int, int>.CreateSubscriberScoped(
            () => given.cold_facade.reusable(() => _connections++, () => { }),
            value => value * 2);
        _failure = Catch.Exception(() => subject.Subscribe(null));
        using var accepted = subject.Subscribe(_received.Add);
    }

    [Fact] void should_reject_the_missing_observer() => _failure.ShouldBeOfExactType<ArgumentNullException>();
    [Fact] void should_connect_for_the_next_subscriber() => _connections.ShouldEqual(1);
    [Fact] void should_deliver_the_source_value_to_the_next_subscriber() => _received.ShouldContainOnly(2);
}
