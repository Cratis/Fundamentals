// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '../Guid';
import { JsonSerializer } from '../JsonSerializer';
import { ValueMap } from '../ValueMap';

const guid = Guid.parse('f0fa7c5e-9f7b-4688-8851-e0b6eeebe28b');

describe('when serializing arrays outside a property', () => {
    const cases: [string, unknown, unknown][] = [
        ['at the root', [guid, null], [guid.toString(), null]],
        ['in another array', { value: [[1], []] }, { value: [[1], []] }],
        ['in a value map', new ValueMap<string, number[]>().set('a', [1]), { a: [1] }],
        ['in an array in a map', new Map([['a', [[1]]]]), { a: [[1]] }]
    ];

    it.each(cases)('should write an array %s', (_, value, expected) => JSON.parse(JsonSerializer.serialize(value)).should.deep.equal(expected));
});
