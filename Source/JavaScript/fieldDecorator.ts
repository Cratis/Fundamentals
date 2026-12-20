// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Constructor } from './Constructor';
import { Field } from './Field';
import { Fields } from './Fields';
import { addFieldToDecoratorMetadata } from './fieldDecoratorMetadata';
import { StandardFieldDecoratorContext } from './StandardFieldDecoratorContext';

/**
 * Serialization options for a decorated field's collection, derived, and generic types.
 * @inline
 */
type fieldOptions = {
    enumerable?: boolean;
    derivatives?: Constructor[];
    genericArguments?: Constructor[];
};

const isFieldOptions = (value: boolean | fieldOptions | undefined): value is fieldOptions => {
    return typeof value === 'object' && value !== null;
};

const resolveOptions = (
    enumerableOrOptions: boolean | fieldOptions | undefined,
    derivatives: Constructor[] | undefined,
    genericArguments: Constructor[] | undefined) => {
    if (isFieldOptions(enumerableOrOptions)) {
        return {
            enumerable: enumerableOrOptions.enumerable || false,
            derivatives: enumerableOrOptions.derivatives || [],
            genericArguments: enumerableOrOptions.genericArguments || []
        };
    }

    return {
        enumerable: enumerableOrOptions || false,
        derivatives: derivatives || [],
        genericArguments: genericArguments || []
    };
};

const standardContextProblem = (context: StandardFieldDecoratorContext): string | undefined => {
    if (context.kind !== 'field') return '@field can only decorate fields';
    if (context.static) return '@field cannot decorate static fields';
    if (context.private) return '@field cannot decorate private fields';
    if (typeof context.name !== 'string') return '@field cannot decorate symbol-named fields';
    if (!context.metadata) return '@field requires standard decorator metadata support';
    return undefined;
};

export function field(targetType: Constructor, enumerableOrOptions?: boolean | fieldOptions, derivatives?: Constructor[], genericArguments?: Constructor[]) {
    const { enumerable, derivatives: actualDerivatives, genericArguments: actualGenericArguments } = resolveOptions(enumerableOrOptions, derivatives, genericArguments);

    function decorator(target: object, propertyKey: string): void;
    function decorator(initialValue: undefined, context: StandardFieldDecoratorContext): void;
    function decorator(targetOrInitialValue: object | undefined, propertyKeyOrContext: string | symbol | StandardFieldDecoratorContext): void {
        if (typeof propertyKeyOrContext === 'object' && propertyKeyOrContext !== null) {
            if (targetOrInitialValue !== undefined) throw new TypeError('@field received an invalid standard field value');
            addStandardField(propertyKeyOrContext);
            return;
        }

        addLegacyField(targetOrInitialValue, propertyKeyOrContext);
    }

    function addStandardField(context: StandardFieldDecoratorContext): void {
        const problem = standardContextProblem(context);
        if (problem) throw new TypeError(problem);

        addFieldToDecoratorMetadata(
            context.metadata!,
            new Field(context.name as string, targetType, enumerable, actualDerivatives, actualGenericArguments));
    }

    function addLegacyField(target: object | undefined, propertyKey: string | symbol): void {
        if (typeof propertyKey === 'symbol') throw new TypeError('@field cannot decorate symbol-named fields');
        if (typeof propertyKey !== 'string') throw new TypeError('@field received an invalid legacy decorator invocation');
        if (!target || typeof target === 'function') throw new TypeError('@field cannot decorate static fields');

        Fields.addFieldToType(target.constructor as Constructor, propertyKey, targetType, enumerable, actualDerivatives, actualGenericArguments);
    }

    return decorator;
}
