// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/* eslint-disable @typescript-eslint/no-explicit-any */

describe('when the metadata api is polyfilled', () => {
    const names = ['defineMetadata', 'getMetadata', 'getOwnMetadata', 'hasMetadata', 'hasOwnMetadata', 'getMetadataKeys', 'getOwnMetadataKeys', 'deleteMetadata', 'metadata'];
    const originals: Record<string, any> = {};
    const key = 'key';
    class Base {
        member = 0;
    }
    class Derived extends Base { }
    let result: {
        inherited: any;
        own: any;
        hasInherited: boolean;
        hasOwnInherited: boolean;
        hasMissing: boolean;
        propertyInherited: any;
        propertyOwn: any;
        propertyOnTarget: any;
        keys: (string | symbol)[];
        ownKeys: (string | symbol)[];
        deleted: boolean;
        afterDelete: boolean;
    };

    beforeAll(async () => {
        for (const name of names) {
            originals[name] = (Reflect as any)[name];
            delete (Reflect as any)[name];
        }

        await import(/* @vite-ignore */ '../reflection?polyfill');

        Reflect.defineMetadata(key, 'class', Base);
        Reflect.defineMetadata('other', 'class-other', Derived);
        Reflect.defineMetadata(key, 'property', Base, 'member');
        Reflect.metadata('decorated', 42)(Base);

        result = {
            inherited: Reflect.getMetadata(key, Derived),
            own: Reflect.getOwnMetadata(key, Derived),
            hasInherited: Reflect.hasMetadata(key, Derived),
            hasOwnInherited: Reflect.hasOwnMetadata(key, Derived),
            hasMissing: Reflect.hasMetadata('missing', Derived),
            propertyInherited: Reflect.getMetadata(key, Derived, 'member'),
            propertyOwn: Reflect.getOwnMetadata(key, Derived, 'member'),
            propertyOnTarget: Reflect.getMetadata(key, Base, 'member'),
            keys: Reflect.getMetadataKeys(Derived),
            ownKeys: Reflect.getOwnMetadataKeys(Derived),
            deleted: Reflect.deleteMetadata(key, Base),
            afterDelete: Reflect.hasMetadata(key, Derived)
        };
    });

    afterAll(() => {
        for (const name of names) {
            (Reflect as any)[name] = originals[name];
        }
    });

    it('should read metadata from the prototype chain', () => result.inherited.should.equal('class'));
    it('should not report inherited metadata as own', () => (result.own === undefined).should.be.true);
    it('should find inherited metadata', () => result.hasInherited.should.be.true);
    it('should not find inherited metadata as own', () => result.hasOwnInherited.should.be.false);
    it('should not find missing metadata', () => result.hasMissing.should.be.false);
    it('should read property metadata through the prototype chain', () => result.propertyInherited.should.equal('property'));
    it('should not report inherited property metadata as own', () => (result.propertyOwn === undefined).should.be.true);
    it('should read property metadata on the target', () => result.propertyOnTarget.should.equal('property'));
    it('should list keys across the prototype chain', () => result.keys.should.have.members(['other', key, 'decorated']));
    it('should list only own keys', () => result.ownKeys.should.deep.equal(['other']));
    it('should delete metadata', () => result.deleted.should.be.true);
    it('should no longer find deleted metadata', () => result.afterDelete.should.be.false);
});
