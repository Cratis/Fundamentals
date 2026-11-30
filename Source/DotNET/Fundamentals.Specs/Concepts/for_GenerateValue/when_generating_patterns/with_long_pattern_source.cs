// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_GenerateValue.when_generating_patterns;

public class with_long_pattern_source : Specification
{
    [Theory]
    [InlineData(32768, false)]
    [InlineData(32769, true)]
    void should_limit_source_independently_of_expanded_length(int length, bool rejected)
    {
        var pattern = $"[A]{{{new string('0', length - 6)}1}}";
        if (rejected)
        {
            Catch.Exception(() => GenerateValue.Pattern(pattern)).ShouldBeOfExactType<InvalidValuePattern>();
        }
        else
        {
            GenerateValue.Pattern(pattern).ShouldEqual("A");
        }
    }

    [Theory]
    [InlineData("]", Checksum.None, typeof(InvalidValuePattern))]
    [InlineData("{yyyy}", Checksum.None, typeof(PatternRequiresGenerationContext))]
    [InlineData("6", Checksum.Mod11, typeof(EmptyPatternSupport))]
    void should_bound_diagnostics_for_long_patterns(string suffix, Checksum checksum, Type exceptionType)
    {
        var pattern = $"[{new string('A', 1024)}]{suffix}";
        var error = Catch.Exception(() => GenerateValue.Pattern(pattern, checksum));
        error.GetType().ShouldEqual(exceptionType);
        error.Message.Length.ShouldBeLessThan(256);
    }
}
