// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Subjects;

namespace Cratis.Reactive.for_ObservableExtensions;

public class when_cleanup_throws_after_reentrant_completion : Specification
{
    readonly Exception _cleanupError = new();
    Exception _failure;
    bool _completed;

    void Because()
    {
        using var source = new Subject<int>();
        var result = this.InvokeAndWrapWithSubject<int>(token =>
        {
            token.Register(() => throw _cleanupError);
            return source;
        });
        using var owner = (IDisposable)result;
        using var observer = result.Subscribe(_ => result.OnCompleted(), () => _completed = true);
        _failure = Catch.Exception(() => source.OnNext(1));
    }

    [Fact] void should_deliver_completion_before_surfacing_cleanup_failure() => _completed.ShouldBeTrue();
    [Fact] void should_surface_the_cleanup_error() => ((_failure as AggregateException)?.InnerException).ShouldBeSame(_cleanupError);
}
