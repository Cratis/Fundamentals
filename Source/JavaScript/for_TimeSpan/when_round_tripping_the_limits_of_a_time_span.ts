// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TimeSpan } from '../TimeSpan';

const limits = ['10675199.02:48:05.4775807', '-10675199.02:48:05.4775808'];

describe('when round tripping the limits of a time span', () => {
    for (const limit of limits) {
        it(`should write ${limit} without rounding`, () => TimeSpan.parse(limit).toString().should.equal(limit));
    }
});
