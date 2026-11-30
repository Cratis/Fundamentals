// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import './reflection';
import { Constructor } from './Constructor';

export class DerivedType {
    static set(target: Constructor, identifier: string, targetType?: Constructor, ...additionalBases: Constructor[]) {
        const registeredBases: Constructor[] = Reflect.getOwnMetadata('derivedTypeBases', target) ?? [];
        const bases = new Set([...registeredBases, ...additionalBases]);
        if (targetType) {
            bases.add(targetType);
        }

        const conflictingBase = [...bases].find(base => DerivedType.getDerivedTypesFor(base)
            .some(type => type !== target && DerivedType.get(type) === identifier));
        if (conflictingBase) {
            throw new Error(`Derived type identifier '${identifier}' is already registered for '${conflictingBase.name}'.`);
        }

        Reflect.defineMetadata('derivedType', identifier, target);
        Reflect.defineMetadata('derivedTypeBases', [...bases], target);
        for (const base of bases) {
            const existing = DerivedType.getDerivedTypesFor(base);
            if (!existing.includes(target)) {
                existing.push(target);
                Reflect.defineMetadata('derivedTypes', existing, base);
            }
        }
    }

    static get(target: Constructor): string {
        return Reflect.getOwnMetadata('derivedType', target);
    }

    static getDerivedTypesFor(targetType: Constructor): Constructor[] {
        return Reflect.getOwnMetadata('derivedTypes', targetType) ?? [];
    }
}
