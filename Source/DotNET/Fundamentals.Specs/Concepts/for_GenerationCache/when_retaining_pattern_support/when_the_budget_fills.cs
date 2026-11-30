// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_GenerationCache.when_retaining_pattern_support;

public class when_the_budget_fills : Specification
{
    GenerationPatternSupport _evicted;
    GenerationPatternSupport _afterEviction;
    GenerationPatternSupport _retained;
    GenerationPatternSupport _afterInsertion;

    void Because()
    {
        _evicted = Build("#A");
        var entryWeight = _evicted.RetainedWeight;
        var cache = new GenerationCache<string, GenerationPatternSupport>(support => support.RetainedWeight, 16 * entryWeight, entryWeight);
        _ = cache.Get("#A", _ => _evicted);
        _retained = cache.Get("#B", Build);
        for (var literal = 'C'; literal <= 'Q'; literal++)
        {
            _ = cache.Get($"#{literal}", Build);
        }

        _afterInsertion = cache.Get("#B", Build);
        _afterEviction = cache.Get("#A", Build);
    }

    [Fact] void should_evict_an_entry_to_stay_within_the_weight_budget() => _afterEviction.ShouldNotBeSame(_evicted);
    [Fact] void should_reuse_support_that_fits_in_the_remaining_budget() => _afterInsertion.ShouldBeSame(_retained);

    static GenerationPatternSupport Build(string pattern) => new(GenerationPattern.Parse(pattern));
}
