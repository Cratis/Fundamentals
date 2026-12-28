// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../JsonSerializer';

describe('when serializing a native map with keys that json cannot hold', () => {
    const cases: [string, Map<unknown, unknown>][] = [
        ['undefined', new Map([[undefined, 1]])],
        ['null', new Map([[null, 1]])],
        ['a symbol', new Map([[Symbol('a'), 1]])],
        ['a function', new Map([[() => 1, 1]])],
        ['a number and its text', new Map<unknown, unknown>([[1, 'a'], ['1', 'b']])],
        ['two objects with the same content', new Map([[{ tenant: 'a' }, 1], [{ tenant: 'a' }, 2]])]
    ];

    it.each(cases)('should refuse %s', (_, map) => (() => JsonSerializer.serialize({ map })).should.throw(Error, 'cannot be written as JSON'));
});
