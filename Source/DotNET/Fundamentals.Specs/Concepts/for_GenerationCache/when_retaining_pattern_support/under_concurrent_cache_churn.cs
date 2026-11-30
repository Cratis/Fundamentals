// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_GenerationCache.when_retaining_pattern_support;

public class under_concurrent_cache_churn : Specification
{
    int _constructions;
    GenerationPatternSupport[] _supports;

    async Task Because()
    {
        var cache = new GenerationCache<string, GenerationPatternSupport>();
        var timeout = TimeSpan.FromSeconds(10);
        using var entered = new ManualResetEventSlim();
        using var resume = new ManualResetEventSlim();

        GenerationPatternSupport BuildShared(string pattern)
        {
            Interlocked.Increment(ref _constructions);
            entered.Set();
            if (!resume.Wait(timeout)) throw new TimeoutException();
            return new(GenerationPattern.Parse(pattern));
        }

        var first = Task.Run(() => cache.Get("##", BuildShared));
        try
        {
            if (!entered.Wait(timeout)) throw new TimeoutException();
            for (var index = 0; index < 128; index++)
            {
                _ = cache.Get($"#{index}", static pattern => new(GenerationPattern.Parse(pattern)));
            }

            var second = Task.Run(() => cache.Get("##", BuildShared));
            resume.Set();
            _supports = await Task.WhenAll(first, second).WaitAsync(timeout);
        }
        finally
        {
            resume.Set();
            await first.WaitAsync(timeout);
        }
    }

    [Fact] void should_build_the_shared_pattern_once() => _constructions.ShouldEqual(1);
    [Fact] void should_return_the_same_completed_support_to_both_callers() => _supports[1].ShouldBeSame(_supports[0]);
}
