// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../JsonSerializer';
import { derivedType } from '../derivedTypeDecorator';
import { field } from '../fieldDecorator';

const identifier = '6f0c7d0e-2a51-4b0c-9d5e-3c1f4c1b7a55';

@derivedType(identifier)
class LabeledMap extends Map<string, number> {
    @field(String)
    label!: string;
}

class LabeledSet extends Set<number> {
    @field(String)
    label!: string;
}

class Model {
    @field(Map, { derivatives: [LabeledMap] })
    map!: Map<string, number>;
}

describe('when a native collection type declares fields', () => {
    const map = new LabeledMap();
    map.label = 'saved';
    const set = new LabeledSet();
    set.label = 'saved';
    const filled = new LabeledSet([1]);

    it('should write the fields and the derived type identifier of a map', () =>
        JSON.parse(JsonSerializer.serialize(map)).should.deep.equal({ _derivedTypeId: identifier, label: 'saved' }));
    it('should write the fields of a set', () => JSON.parse(JsonSerializer.serialize(set)).should.deep.equal({ label: 'saved' }));
    it('should read the fields of a map', () => JsonSerializer.deserialize(LabeledMap, '{"label":"saved"}').label.should.equal('saved'));
    it('should read a derived type from a field declared as a map', () => {
        const { map } = JsonSerializer.deserialize(Model, `{"map":{"_derivedTypeId":"${identifier}","label":"saved"}}`);
        map.should.be.instanceof(LabeledMap);
        (map as LabeledMap).label.should.equal('saved');
        map.size.should.equal(0);
    });
    it('should read the fields of a set', () => JsonSerializer.deserialize(LabeledSet, '{"label":"saved"}').label.should.equal('saved'));
    it('should refuse to write entries that would be lost', () =>
        (() => JsonSerializer.serialize(filled)).should.throw(Error, 'cannot be written as JSON'));
});
