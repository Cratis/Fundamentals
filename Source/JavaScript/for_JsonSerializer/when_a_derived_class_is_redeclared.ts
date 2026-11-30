// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DerivedType } from '../DerivedType';
import { JsonSerializer } from '../JsonSerializer';
import { derivedType } from '../derivedTypeDecorator';
import { field } from '../fieldDecorator';

class Root {}
class Base extends Root {}
class ExplicitBase {}

class Container {
    @field(Root)
    root!: Root;

    @field(Base)
    base!: Base;

    @field(ExplicitBase)
    explicit!: ExplicitBase;
}

const declareDerived = () => class Reloaded extends Base {};

describe('when a derived class is redeclared', () => {
    const identifier = 'reloaded-id';
    const value = { [JsonSerializer.DerivedTypeIdProperty]: identifier };
    const json = JSON.stringify({ root: value, base: value, explicit: value });
    let replacement: ReturnType<typeof declareDerived>;
    let result: Container;

    beforeAll(() => {
        const original = declareDerived();
        derivedType(identifier, ExplicitBase)(original);
        replacement = declareDerived();
        derivedType(identifier)(replacement);
        result = JsonSerializer.deserialize(Container, json);
    });

    for (const [key, baseType] of [['root', Root], ['base', Base], ['explicit', ExplicitBase]] as const) {
        it(`should replace the registration under ${baseType.name}`, () => {
            DerivedType.getDerivedTypesFor(baseType).should.deep.equal([replacement]);
        });

        it(`should deserialize ${key} as the new constructor`, () => result[key].constructor.should.equal(replacement));
    }
});
