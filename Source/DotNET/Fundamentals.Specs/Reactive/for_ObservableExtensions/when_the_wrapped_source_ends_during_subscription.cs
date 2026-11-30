// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Reactive.for_TransformingSubject.given;

namespace Cratis.Reactive.for_ObservableExtensions;

public class when_the_wrapped_source_ends_during_subscription : Specification
{
    readonly Exception _error = new();
    readonly List<Exception> _errors = [];
    readonly List<int> _values = [];
    readonly List<int> _cancellations = [];
    readonly List<int> _releases = [];
    int _completions;

    void Because()
    {
        foreach (var complete in new[] { true, false })
        {
            using var source = new tracked_source
            {
                onSubscribe = observer =>
                {
                    observer.OnNext(1);
                    if (complete) observer.OnCompleted();
                    else observer.OnError(_error);
                }
            };
            var cancellations = 0;
            var result = this.InvokeAndWrapWithSubject<int>(token =>
            {
                token.Register(() => cancellations++);
                return source;
            });
            using var owner = (IDisposable)result;
            using var observer = result.Subscribe(_values.Add, _errors.Add, () => _completions++);
            _cancellations.Add(cancellations);
            _releases.Add(source.releases);
        }
    }

    [Fact] void should_cancel_once_on_each_path() => _cancellations.ShouldEqual([1, 1]);
    [Fact] void should_release_each_handle_returned_after_termination() => _releases.ShouldEqual([1, 1]);
    [Fact] void should_replay_the_last_source_value() => _values.ShouldEqual([1, 1]);
    [Fact] void should_replay_completion() => _completions.ShouldEqual(1);
    [Fact] void should_replay_the_original_error() => _errors.ShouldContainOnly(_error);
}
