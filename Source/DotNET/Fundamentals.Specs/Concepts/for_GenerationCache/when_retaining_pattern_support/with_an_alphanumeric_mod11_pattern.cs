// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_GenerationCache.when_retaining_pattern_support;

public class with_an_alphanumeric_mod11_pattern : Specification
{
    [Fact]
    void should_fit_in_the_cache_entry_budget()
    {
        var support = new GenerationPatternSupport(GenerationPattern.Parse("*{16}", Checksum.Mod11));
        support.RetainedWeight.ShouldBeLessThanOrEqual(GenerateValue.SupportCacheEntryWeightLimit);
    }
}
