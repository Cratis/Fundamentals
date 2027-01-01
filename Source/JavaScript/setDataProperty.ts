// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * Sets a property whose name comes from the data being converted.
 * @param {Record<string, unknown>} target The object to set the property on.
 * @param {string} name The name of the property.
 * @param {*} value The value of the property.
 * @remarks
 * Assigning '__proto__' does not create a property, so that key is defined instead. It is then kept as
 * an ordinary property, as JSON.parse does.
 */
export const setDataProperty = (target: Record<string, unknown>, name: string, value: unknown): void => {
    if (name === '__proto__') {
        Object.defineProperty(target, name, { value, enumerable: true, writable: true, configurable: true });
    } else {
        target[name] = value;
    }
};
