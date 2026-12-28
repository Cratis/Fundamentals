// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Constructor } from '../Constructor';
import { Fields } from '../Fields';
import { JsonSerializer } from '../JsonSerializer';

const deserializeWithFieldOnArray = (json: string): unknown[] => {
    // The specs share one runtime, so a field left on Array would reach all of them.
    Fields.addFieldToType(Array as Constructor, '0', Date, false, [], []);
    try {
        return JsonSerializer.deserialize(Array, json);
    } finally {
        Reflect.deleteMetadata('fields', Array);
    }
};

describe('when deserializing to an array', () => {
    const elements = JsonSerializer.deserialize(Array, '[1,"a",[2]]');
    const converted = deserializeWithFieldOnArray('["2026-01-02T00:00:00.000Z"]');

    it('should keep the elements', () => elements.should.deep.equal([1, 'a', [2]]));
    it('should convert an element with a declared field', () => converted[0]!.should.be.instanceof(Date));
});
