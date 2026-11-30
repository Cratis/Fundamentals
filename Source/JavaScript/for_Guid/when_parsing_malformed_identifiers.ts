// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '../Guid';

const malformed = [
    '1gf7990b-0b05-af48-aa1a-df78be031808',
    '02f7990b-0b05-af48-aa1a-df78be03180800',
    '02f7990b-0b05-af48-aa1adf78be031808',
    '02f7990b-0b05-af48-aa1a-df78be031808\n',
    '02f7990b0b05af48aa1adf78be031808',
    '{02f7990b-0b05-af48-aa1a-df78be031808}'
];

describe('when parsing malformed identifiers', () => {
    for (const identifier of malformed) {
        it(`should reject ${JSON.stringify(identifier)}`, () => (() => Guid.parse(identifier)).should.throw(Error));
    }
});
