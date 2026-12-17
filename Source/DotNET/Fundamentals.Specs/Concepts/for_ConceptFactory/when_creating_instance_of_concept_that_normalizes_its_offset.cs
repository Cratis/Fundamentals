// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Concepts.for_ConceptFactory;

public class when_creating_instance_of_concept_that_normalizes_its_offset : Specification
{
    DateTimeOffset input;
    UtcNormalizingConcept result;

    void Establish() => input = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(2));

    void Because() => result = ConceptFactory.CreateConceptInstance(typeof(UtcNormalizingConcept), input) as UtcNormalizingConcept;

    [Fact] void should_preserve_the_supplied_offset() => result.Value.Offset.ShouldEqual(input.Offset);
}
