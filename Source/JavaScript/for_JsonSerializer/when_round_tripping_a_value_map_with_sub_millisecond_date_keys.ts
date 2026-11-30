// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../JsonSerializer';
import { ValueMap } from '../ValueMap';
import { field } from '../fieldDecorator';

class Totals {
    @field(ValueMap, { genericArguments: [Date, Number] })
    byDate!: ValueMap<Date, number>;
}

describe('when round tripping a value map with sub-millisecond date keys', () => {
    const input = { byDate: { '2024-06-15T12:34:56.1234567Z': 1, '2024-06-15T12:34:56.1234568Z': 2 } };
    const result = JsonSerializer.deserialize(Totals, JSON.stringify(input));

    it('should keep both entries', () => [...result.byDate.entries()].should.have.lengthOf(2));
    it('should expose the keys as dates', () => [...result.byDate.entries()].every(([key]) => key instanceof Date).should.be.true);
    it('should not match a key rounded down to a millisecond', () => (result.byDate.get(new Date('2024-06-15T12:34:56.123Z')) === undefined).should.be.true);
    it('should write both original keys and their values', () => JSON.parse(JsonSerializer.serialize(result)).should.deep.equal(input));
});
