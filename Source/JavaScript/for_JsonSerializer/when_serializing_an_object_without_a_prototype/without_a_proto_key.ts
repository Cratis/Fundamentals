// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../../JsonSerializer';

describe('when serializing an object without a prototype without a proto key', () => {
    let written: unknown;

    beforeEach(() => {
        const content = Object.create(null);
        content.name = 'first';
        written = JSON.parse(JsonSerializer.serialize({ content }));
    });

    it('should write its content', () => [written].should.deep.equal([JSON.parse('{"content":{"name":"first"}}')]));
});
