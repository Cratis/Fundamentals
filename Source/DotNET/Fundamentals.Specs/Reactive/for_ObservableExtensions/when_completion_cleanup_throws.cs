// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Subjects;

namespace Cratis.Reactive.for_ObservableExtensions;

public class when_completion_cleanup_throws : Specification
{
    readonly Exception _cleanupError = new();
    CancellationToken _token;
    Exception _failure;
    Exception _accessAfterCleanup;
    bool _completed;

    void Because()
    {
        using var source = new Subject<int>();
        var result = this.InvokeAndWrapWithSubject<int>(token =>
        {
            _token = token;
            token.Register(() => throw _cleanupError);
            return source;
        });
        using var owner = (IDisposable)result;
        using var observer = result.Subscribe(_ => { }, () => _completed = true);
        _failure = Catch.Exception(result.OnCompleted);
        _accessAfterCleanup = Catch.Exception(() => _ = _token.WaitHandle);
    }

    [Fact] void should_deliver_completion() => _completed.ShouldBeTrue();
    [Fact] void should_surface_the_cleanup_error() => ((_failure as AggregateException)?.InnerException).ShouldBeSame(_cleanupError);
    [Fact] void should_dispose_the_token_source_even_if_cancellation_throws() => _accessAfterCleanup.ShouldBeOfExactType<ObjectDisposedException>();
}
