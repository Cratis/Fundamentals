// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { field } from '../../fieldDecorator';
import { JsonSerializer } from '../../JsonSerializer';

class Envelope {
    @field(Object)
    content!: object;
}

for (const value of [null, 'forty two', { nickname: 'ace' }]) {
    describe(`when round tripping objects with reserved key names with a proto key holding ${JSON.stringify(value)} in a nested object field`, () => {
        const json = `{"content":{"name":"first","__proto__":${JSON.stringify(value)}}}`;
        let content: object;
        let written: unknown;

        beforeEach(() => {
            const read = JsonSerializer.deserialize(Envelope, json);
            content = read.content;
            written = JSON.parse(JsonSerializer.serialize(read));
        });

        it('should keep the key as an ordinary property', () => [Object.getOwnPropertyDescriptor(content, '__proto__')].should.deep.equal([{ value, enumerable: true, writable: true, configurable: true }]));
        it('should have the prototype of a plain object', () => (Object.getPrototypeOf(content) === Object.prototype).should.be.true);
        it('should not expose names from the value', () => ('nickname' in content).should.be.false);
        it('should not affect other objects', () => ('nickname' in {}).should.be.false);
        it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
    });
}
