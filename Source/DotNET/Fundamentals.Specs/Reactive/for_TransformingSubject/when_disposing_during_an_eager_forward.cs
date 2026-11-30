// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Subjects;

namespace Cratis.Reactive.for_TransformingSubject;

public class when_disposing_during_an_eager_forward : Specification
{
    readonly List<int> _received = [];
    Exception _publisherFailure;
    Exception _lateSubscriptionFailure;

    async Task Because()
    {
        var timeout = TimeSpan.FromSeconds(5);
        var forwarding = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var source = new Subject<int>();
        using var subject = new TransformingSubject<int, int>(source, value =>
        {
            forwarding.SetResult();
            resume.Task.WaitAsync(timeout).GetAwaiter().GetResult();
            return value * 2;
        });
        using var observer = subject.Subscribe(_received.Add);
        var publishing = Task.Run(() => Catch.Exception(() => source.OnNext(2)));
        try
        {
            await forwarding.Task.WaitAsync(timeout);
            subject.Dispose();
        }
        finally
        {
            resume.SetResult();
        }
        _publisherFailure = await publishing.WaitAsync(timeout);
        _lateSubscriptionFailure = Catch.Exception(() => subject.Subscribe(_ => { }));
    }

    [Fact] void should_allow_the_admitted_value_to_reach_the_observer() => _received.ShouldContainOnly(4);
    [Fact] void should_not_throw_into_the_publisher() => _publisherFailure.ShouldBeNull();
    [Fact] void should_dispose_the_replay_after_the_forward() => _lateSubscriptionFailure.ShouldBeOfExactType<ObjectDisposedException>();
}
