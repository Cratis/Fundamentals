// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Subjects;

namespace Cratis.Reactive.for_ObservableExtensions;

public class when_ending_a_wrapping_subject : Specification
{
    readonly Exception _error = new();
    readonly List<Exception> _errors = [];
    readonly List<bool> _sourceHasObservers = [];
    readonly List<int> _cancellations = [];
    int _completions;

    void Because()
    {
        foreach (var ending in new[] { "completion", "error", "disposal" })
        {
            using var source = new Subject<int>();
            var cancellations = 0;
            var result = this.InvokeAndWrapWithSubject<int>(token =>
            {
                token.Register(() => cancellations++);
                return source;
            });
            using var owner = (IDisposable)result;
            using var observer = result.Subscribe(_ => { }, _errors.Add, () => _completions++);
            switch (ending)
            {
                case "completion":
                    result.OnCompleted();
                    result.OnCompleted();
                    break;
                case "error":
                    result.OnError(_error);
                    result.OnError(_error);
                    break;
                default:
                    owner.Dispose();
                    owner.Dispose();
                    break;
            }
            _sourceHasObservers.Add(source.HasObservers);
            _cancellations.Add(cancellations);
        }
    }

    [Fact] void should_detach_the_source_on_each_path() => _sourceHasObservers.ShouldEqual([false, false, false]);
    [Fact] void should_cancel_the_token_once_on_each_path() => _cancellations.ShouldEqual([1, 1, 1]);
    [Fact] void should_deliver_completion_once() => _completions.ShouldEqual(1);
    [Fact] void should_deliver_the_original_error_once() => _errors.ShouldContainOnly(_error);
}
