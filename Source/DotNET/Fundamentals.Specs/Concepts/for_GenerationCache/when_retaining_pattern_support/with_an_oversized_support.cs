// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_GenerationCache.when_retaining_pattern_support;

public class with_an_oversized_support : Specification
{
    GenerationPatternSupport _first;
    GenerationPatternSupport _second;

    void Because()
    {
        var cache = new GenerationCache<string, GenerationPatternSupport>(support => support.RetainedWeight, 32_768, 2_048);
        _first = cache.Get("?{16}", pattern => new(GenerationPattern.Parse(pattern)));
        _second = cache.Get("?{16}", pattern => new(GenerationPattern.Parse(pattern)));
    }

    [Fact] void should_rebuild_the_support_on_a_later_request() => _second.ShouldNotBeSame(_first);
    [Fact] void should_return_the_full_support_each_time() => _second.Count.ShouldEqual(_first.Count);
}
