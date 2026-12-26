// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../../JsonSerializer';

for (const value of [null, 'forty two', { nickname: 'ace' }]) {
    describe(`when round tripping objects with reserved key names with a proto key holding ${JSON.stringify(value)} on an object target`, () => {
        const json = `{"name":"first","__proto__":${JSON.stringify(value)}}`;
        let read: object;
        let written: unknown;

        beforeEach(() => {
            read = JsonSerializer.deserialize(Object, json);
            written = JSON.parse(JsonSerializer.serialize(read));
        });

        it('should keep the key as an ordinary property', () => [Object.getOwnPropertyDescriptor(read, '__proto__')].should.deep.equal([{ value, enumerable: true, writable: true, configurable: true }]));
        it('should keep the other keys', () => Object.keys(read).should.deep.equal(['name', '__proto__']));
        it('should have the prototype of a plain object', () => (Object.getPrototypeOf(read) === Object.prototype).should.be.true);
        it('should not expose names from the value', () => ('nickname' in read).should.be.false);
        it('should not affect other objects', () => ('nickname' in {}).should.be.false);
        it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
    });
}
