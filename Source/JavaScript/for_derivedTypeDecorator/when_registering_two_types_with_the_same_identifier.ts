// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DerivedType } from '../DerivedType';
import { derivedType } from '../derivedTypeDecorator';

class Base {}
class Intermediate extends Base {}
class First extends Base {}
class Second extends Intermediate {}

derivedType('shared-id')(First);

describe('when registering two types with the same identifier', () => {
    let rejected: boolean;

    beforeEach(() => {
        rejected = false;
        try {
            derivedType('shared-id')(Second);
        } catch (error) {
            rejected = error instanceof Error;
        }
    });

    it('should reject the conflicting registration under their common base', () => rejected.should.be.true);
    it('should not leave a registration under the intermediate base', () => DerivedType.getDerivedTypesFor(Intermediate).should.be.empty);
});
