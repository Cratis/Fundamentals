// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ConceptAs } from '../ConceptAs';
import { DateOnly } from '../DateOnly';
import { Guid } from '../Guid';
import { JsonSerializer } from '../JsonSerializer';
import { ValueMap } from '../ValueMap';

class Identifier extends ConceptAs<string> { }
class Totals extends Map<string, number> { }

const guid = Guid.parse('f0fa7c5e-9f7b-4688-8851-e0b6eeebe28b');
const date = new Date('2022-10-07T15:51:00.000Z');

describe('when serializing native maps and sets', () => {
    const cases: [string, unknown, unknown][] = [
        ['a map', new Map([['a', 1], ['b', 2]]), { a: 1, b: 2 }],
        ['a set', new Set([1, 2]), [1, 2]],
        ['an empty map', { value: new Map() }, { value: {} }],
        ['an empty set', { value: new Set() }, { value: [] }],
        ['a map on a member', { value: new Map([['a', 1]]) }, { value: { a: 1 } }],
        ['a set on a member', { value: new Set(['a']) }, { value: ['a'] }],
        ['maps and sets in an array', { value: [new Map([['a', 1]]), new Set([1])] }, { value: [{ a: 1 }, [1]] }],
        ['a map in a map', new Map([['a', new Map([['b', 1]])]]), { a: { b: 1 } }],
        ['a set in a value map', new ValueMap<string, Set<number>>().set('a', new Set([1])), { a: [1] }],
        ['an array in a map', new Map([['a', [1, 2]]]), { a: [1, 2] }],
        ['an array in a set', new Set([[1, 2]]), [[1, 2]]],
        ['well-known types in a map', new Map([['a', guid]]), { a: guid.toString() }],
        ['concepts in a set', new Set([new Identifier('a')]), ['a']],
        ['a null value in a map', new Map([['a', null]]), { a: null }],
        ['a type deriving from a map', new Totals([['a', 1]]), { a: 1 }],
        ['number keys', new Map([[1, 'a']]), { '1': 'a' }],
        ['boolean keys', new Map([[true, 'a']]), { 'true': 'a' }],
        ['bigint keys', new Map([[1n, 'a']]), { '1': 'a' }],
        ['guid keys', new Map([[guid, 1]]), { [guid.toString()]: 1 }],
        ['date keys', new Map([[date, 1]]), { '2022-10-07T15:51:00.000Z': 1 }],
        ['date only keys', new Map([[DateOnly.parse('2022-10-07'), 1]]), { '2022-10-07': 1 }],
        ['concept keys', new Map([[new Identifier('a'), 1]]), { '"a"': 1 }],
        ['object keys', new Map([[{ tenant: 'a' }, 1]]), { '{"tenant":"a"}': 1 }]
    ];

    it.each(cases)('should write %s', (_, value, expected) => JSON.parse(JsonSerializer.serialize(value)).should.deep.equal(expected));

    it('should write a key named after the prototype as data', () =>
        JsonSerializer.serialize(new Map([['__proto__', 1]])).should.equal('{"__proto__":1}'));
});
