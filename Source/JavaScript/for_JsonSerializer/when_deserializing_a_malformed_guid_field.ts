// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '../Guid';
import { JsonSerializer } from '../JsonSerializer';
import { field } from '../fieldDecorator';

class Model {
    @field(Guid)
    identifier!: Guid;
}

describe('when deserializing a malformed guid field', () => {
    const json = JSON.stringify({ identifier: '1gf7990b-0b05-af48-aa1a-df78be031808' });

    it('should reject the identifier', () => (() => JsonSerializer.deserialize(Model, json)).should.throw(Error));
});
