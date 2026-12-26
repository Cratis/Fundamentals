// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../../JsonSerializer';

for (const value of [null, 'forty two', { nickname: 'ace' }]) {
    describe(`when round tripping objects with reserved key names with a nested constructor key holding ${JSON.stringify(value)}`, () => {
        const nested = `{"name":"first","constructor":${JSON.stringify(value)}}`;
        const json = `{"child":${nested},"list":[${nested}]}`;
        let read: object;
        let written: unknown;

        beforeEach(() => {
            read = JsonSerializer.deserialize(Object, json);
            written = JSON.parse(JsonSerializer.serialize(read));
        });

        it('should read the same content', () => [read].should.deep.equal([JSON.parse(json)]));
        it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
    });
}
