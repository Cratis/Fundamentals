// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../../JsonSerializer';

describe('when round tripping objects with reserved key names with constructor and prototype keys', () => {
    const json = '{"constructor":{"prototype":{"nickname":"ace"}},"prototype":"first"}';
    let read: object;
    let written: unknown;

    beforeEach(() => {
        read = JsonSerializer.deserialize(Object, json);
        written = JSON.parse(JsonSerializer.serialize(read));
    });

    it('should read the same content', () => [read].should.deep.equal([JSON.parse(json)]));
    it('should have the prototype of a plain object', () => (Object.getPrototypeOf(read) === Object.prototype).should.be.true);
    it('should not affect other objects', () => ('nickname' in {}).should.be.false);
    it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
});
