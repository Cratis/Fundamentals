// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Tasks.for_AsyncManualResetEvent;

public class when_setting_after_a_reset : Specification
{
    readonly AsyncManualResetEvent _event = new();
    bool _ranInline;

    void Establish()
    {
        _event.Set();
        _event.Reset();
    }

    async Task Because()
    {
        var settingThread = Environment.CurrentManagedThreadId;
        var setting = true;
        var continuation = _event.WaitAsync().ContinueWith(
            _ => Environment.CurrentManagedThreadId == settingThread && setting,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        _event.Set();
        setting = false;
        _ranInline = await continuation.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact] void should_not_run_the_waiter_inline() => _ranInline.ShouldBeFalse();
}
