// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '../Guid';

const canonical = '02f7990b-0b05-af48-aa1a-df78be031808';
const inputs = [canonical, canonical.toUpperCase(), '02F7990b-0B05-Af48-aa1A-Df78Be031808'];

describe('when parsing', () => {
    for (const input of inputs) {
        it(`should parse ${input} as the same identifier`, () => Guid.parse(input).toString().should.equal(canonical));
    }
});
