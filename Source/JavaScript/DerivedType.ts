// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import './reflection';
import { Constructor } from './Constructor';

export class DerivedType {
    static set(target: Constructor, identifier: string, targetType?: Constructor, ...additionalBases: Constructor[]) {
        const bases = new Set([...DerivedType.getRegisteredBases(target), ...additionalBases]);
        if (targetType) {
            bases.add(targetType);
        }

        const redeclared = DerivedType.collectRedeclarations(target, identifier, bases);
        Reflect.defineMetadata('derivedType', identifier, target);
        Reflect.defineMetadata('derivedTypeBases', [...bases], target);
        for (const base of bases) {
            const existing = DerivedType.getDerivedTypesFor(base);
            const updated = new Set(existing.map(type => redeclared.has(type) ? target : type));
            updated.add(target);
            existing.splice(0, existing.length, ...updated);
            Reflect.defineMetadata('derivedTypes', existing, base);
        }
        for (const type of redeclared) {
            Reflect.deleteMetadata('derivedTypeBases', type);
        }
    }

    private static collectRedeclarations(target: Constructor, identifier: string, bases: Set<Constructor>): Set<Constructor> {
        const redeclared = new Set<Constructor>();
        // Include and validate every base of a redeclared constructor before changing any registrations.
        for (const base of bases) {
            const matches = DerivedType.getDerivedTypesFor(base).filter(type => type !== target && DerivedType.get(type) === identifier);
            if (matches.some(type => type.name !== target.name)) {
                throw new Error(`Derived type identifier '${identifier}' is already registered for '${base.name}'.`);
            }

            for (const type of matches) {
                redeclared.add(type);
                DerivedType.getRegisteredBases(type).forEach(previousBase => bases.add(previousBase));
            }
        }
        return redeclared;
    }

    private static getRegisteredBases(target: Constructor): Constructor[] {
        return Reflect.getOwnMetadata('derivedTypeBases', target) ?? [];
    }

    static get(target: Constructor): string {
        return Reflect.getOwnMetadata('derivedType', target);
    }

    static getDerivedTypesFor(targetType: Constructor): Constructor[] {
        return Reflect.getOwnMetadata('derivedTypes', targetType) ?? [];
    }
}
