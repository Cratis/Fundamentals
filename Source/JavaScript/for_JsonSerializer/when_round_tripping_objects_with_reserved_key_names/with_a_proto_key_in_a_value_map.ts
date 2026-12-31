// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { field } from '../../fieldDecorator';
import { JsonSerializer } from '../../JsonSerializer';
import { ValueMap } from '../../ValueMap';

class Inventory {
    @field(ValueMap, { genericArguments: [String, Object] })
    items!: ValueMap<string, object>;
}

describe('when round tripping objects with reserved key names with a proto key in a value map', () => {
    const json = '{"items":{"first":{"count":1},"__proto__":{"count":2}}}';
    let read: Inventory;
    let written: unknown;

    beforeEach(() => {
        read = JsonSerializer.deserialize(Inventory, json);
        written = JSON.parse(JsonSerializer.serialize(read));
    });

    it('should read the entry', () => read.items.get('__proto__')!.should.deep.equal({ count: 2 }));
    it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
});
