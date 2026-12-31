// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../../JsonSerializer';

for (const value of [null, 'forty two', { nickname: 'ace' }]) {
    describe(`when round tripping objects with reserved key names with a proto key holding ${JSON.stringify(value)} below an object target`, () => {
        const json = `{"child":{"name":"first","__proto__":${JSON.stringify(value)}}}`;
        let written: unknown;

        beforeEach(() => {
            written = JSON.parse(JsonSerializer.serialize(JsonSerializer.deserialize(Object, json)));
        });

        it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
    });
}
