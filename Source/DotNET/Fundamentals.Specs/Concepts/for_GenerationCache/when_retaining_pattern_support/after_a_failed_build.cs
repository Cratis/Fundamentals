// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_GenerationCache.when_retaining_pattern_support;

public class after_a_failed_build : Specification
{
    Exception _initialFailure;
    GenerationPatternSupport _recovered;
    GenerationPatternSupport _cached;
    int _builds;

    void Because()
    {
        var cache = new GenerationCache<string, GenerationPatternSupport>();
        _initialFailure = Catch.Exception(() => cache.Get("#", Build));
        _recovered = cache.Get("#", Build);
        _cached = cache.Get("#", Build);
    }

    [Fact] void should_surface_the_initial_failure() => _initialFailure.ShouldBeOfExactType<InvalidOperationException>();
    [Fact] void should_attempt_construction_again() => _builds.ShouldEqual(2);
    [Fact] void should_retain_the_successful_retry() => _cached.ShouldBeSame(_recovered);

    GenerationPatternSupport Build(string pattern)
    {
        if (++_builds == 1) throw new InvalidOperationException();
        return new(GenerationPattern.Parse(pattern));
    }
}
