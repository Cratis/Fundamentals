// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Json.for_ComplexKeyDictionaryJsonConverterFactory;

public class when_asking_can_convert_for_read_only_dictionary_without_concept_key : Specification
{
    bool _result;

    void Because() => _result = new ComplexKeyDictionaryJsonConverterFactory().CanConvert(typeof(IReadOnlyDictionary<Version, int>));

    [Fact] void should_not_be_able_to_convert() => _result.ShouldBeFalse();
}
