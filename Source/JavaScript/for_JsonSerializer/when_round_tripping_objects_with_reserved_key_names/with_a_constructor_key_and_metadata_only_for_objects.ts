// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import sinon from 'sinon';
import { JsonSerializer } from '../../JsonSerializer';

for (const value of [null, 'forty two']) {
    describe(`when round tripping objects with reserved key names with a constructor key holding ${JSON.stringify(value)} and metadata only for objects`, () => {
        const json = `{"constructor":${JSON.stringify(value)},"child":{"constructor":${JSON.stringify(value)}}}`;
        let written: unknown;

        beforeEach(() => {
            const getOwnMetadata = Reflect.getOwnMetadata;
            // The reflect-metadata package only accepts objects and functions as the target.
            sinon.stub(Reflect, 'getOwnMetadata').callsFake((key: unknown, target: object) => {
                if (Object(target) !== target) throw new TypeError();
                return getOwnMetadata.call(Reflect, key, target);
            });
            written = JSON.parse(JsonSerializer.serialize(JsonSerializer.deserialize(Object, json)));
        });

        afterEach(() => sinon.restore());

        it('should write the same content', () => [written].should.deep.equal([JSON.parse(json)]));
    });
}
