// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../JsonSerializer';

describe('when round tripping an object with ordinary keys', () => {
    const json = '{"_derivedTypeId":"some-type","number":42,"string":"forty two","nothing":null,"list":[1,2],"child":{"flag":true}}';
    let read: object;
    let written: unknown;

    beforeEach(() => {
        read = JsonSerializer.deserialize(Object, json);
        written = JSON.parse(JsonSerializer.serialize(read));
    });

    it('should read the same content', () => [read].should.deep.equal([JSON.parse(json)]));
    it('should have the prototype of a plain object', () => (Object.getPrototypeOf(read) === Object.prototype).should.be.true);
    it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
});
