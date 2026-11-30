// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../JsonSerializer';
import { derivedType } from '../derivedTypeDecorator';
import { field } from '../fieldDecorator';

class Base {}

@derivedType('1')
class Derived extends Base {}

class Container {
    @field(Base)
    item!: Base;
}

describe('when matching a derived type discriminator', () => {
    const deserialize = (discriminator: unknown) => JsonSerializer.deserialize(Container, JSON.stringify({
        item: { [JsonSerializer.DerivedTypeIdProperty]: discriminator }
    })).item;

    it('should select the derived type for the exact string', () => deserialize('1').constructor.should.equal(Derived));
    for (const discriminator of [1, true, ['1'], '01']) {
        it(`should use the base type for ${JSON.stringify(discriminator)}`, () => deserialize(discriminator).constructor.should.equal(Base));
    }
});
