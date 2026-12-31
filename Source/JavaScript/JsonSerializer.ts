// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Constructor } from './Constructor';
import { DerivedType } from './DerivedType';
import { preserveDateMapKey, serializeDateMapKey } from './dateMapKey';
import { registerModuleInstance } from './duplicateInstanceGuard';
import { Field } from './Field';
import { Fields } from './Fields';
import { Guid } from './Guid';
import { DateOnly } from './DateOnly';
import { setDataProperty } from './setDataProperty';
import { TimeOnly } from './TimeOnly';
import { TimeSpan } from './TimeSpan';
import { conceptAsTypeKey, dateOnlyTypeKey, declaredTypeKey, guidTypeKey, timeOnlyTypeKey, timeSpanTypeKey, typeKeyOf, valueMapTypeKey } from './typeKey';
import { ValueMap } from './ValueMap';
import { 
    JsonConverter, 
    DateJsonConverter, 
    DateOnlyJsonConverter,
    GuidJsonConverter, 
    TimeOnlyJsonConverter,
    TimeSpanJsonConverter, 
    PointJsonConverter,
    LineStringJsonConverter,
    PolygonJsonConverter,
    ValueMapJsonConverter
} from './json';

/* eslint-disable @typescript-eslint/no-explicit-any */

type typeSerializer = (value: any) => any;

// A second copy of this package in the same realm builds its own registry here, and brings its own
// class objects. Convertible values still cross between the copies, because a type is recognized by
// the key it declares - but a converter registered on one copy reaches only that one, and a version
// pinned at the top level never reaches a nested copy. Announce it where the state that cannot be
// shared is built.
registerModuleInstance();

// Initialize converters
const converters: JsonConverter[] = [
    new DateJsonConverter(),
    new DateOnlyJsonConverter(),
    new GuidJsonConverter(),
    new TimeOnlyJsonConverter(),
    new TimeSpanJsonConverter(),
    new PointJsonConverter(),
    new LineStringJsonConverter(),
    new PolygonJsonConverter(),
    new ValueMapJsonConverter()
];

// Converters are found by the key a type declares, and only by the constructor when it declares none.
// Keying on the constructor alone is what made a second copy of this package silently fatal: each copy
// brings its own Guid, ConceptAs and ValueMap class objects, so neither recognized the other's. A key
// crosses that boundary; a class object does not. A consumer's own type has no key and is found by
// constructor, which is exact and needs nothing to cross.
const keyedConverters: Map<string, JsonConverter> = new Map<string, JsonConverter>();
const typeConverters: Map<Constructor, JsonConverter> = new Map<Constructor, JsonConverter>();

const registerConverterFor = (converter: JsonConverter) => {
    const key = declaredTypeKey(converter.type);
    if (key !== undefined) {
        keyedConverters.set(key, converter);
    }

    typeConverters.set(converter.type, converter);
};

converters.forEach(registerConverterFor);

/**
 * Finds the converter registered for a type, if any.
 * @param {Constructor} type The type to convert.
 * @returns {JsonConverter | undefined} The converter, or undefined when the type has none.
 */
const converterFor = (type: Constructor | undefined): JsonConverter | undefined => {
    if (!type) return undefined;

    const key = declaredTypeKey(type);
    const keyed = key === undefined ? undefined : keyedConverters.get(key);
    return keyed ?? typeConverters.get(type);
};

/**
 * Checks whether a type is a ValueMap, including one from another copy of this package.
 * @param {Constructor} type The type to check.
 * @returns {boolean} True when the type is a ValueMap.
 */
const isValueMap = (type: Constructor | undefined): boolean => declaredTypeKey(type) === valueMapTypeKey;

// Add primitive type converters that don't need a full JsonConverter class
const primitiveConverters: Map<Constructor, typeSerializer> = new Map<Constructor, typeSerializer>([
    [Number, (value: number) => value],
    [String, (value: string) => value],
    [Boolean, (value: boolean) => value]
]);

const primitiveSerializers: Map<Constructor, typeSerializer> = new Map<Constructor, typeSerializer>([
    [Number, (value: any) => value],
    [String, (value: any) => value],
    [Boolean, (value: any) => value]
]);

/**
 * Checks if a constructor is a ConceptAs type.
 * @param {Constructor} type The constructor to check.
 * @returns {boolean} True if the type extends ConceptAs.
 * @remarks
 * Reads the key rather than walking the prototype chain looking for this copy's ConceptAs. The key is a
 * static and a static is inherited, so every type deriving from ConceptAs carries it - including one
 * deriving from another copy's ConceptAs, which a prototype walk could never recognize.
 */
const isConceptAs = (type: Constructor): boolean => typeKeyOf(type) === conceptAsTypeKey;

const serializeValueForType = (type: Constructor, value: any) => {
    if (!value) return value;

    // If it's a ConceptAs instance, unwrap it and serialize the inner value recursively
    // This follows the C# pattern: recognize as concept, unwrap, then call serializer
    if (isConceptAs(value.constructor)) {
        const innerValue = value.value;
        // Recursively serialize the inner value to handle complex types
        // Use .constructor directly which works reliably for both primitives and objects
        return serializeValueForType(innerValue.constructor, innerValue);
    }

    // Check if there's a registered converter
    const converter = converterFor(type);
    if (converter) {
        return converter.write(value);
    }
    
    // Check primitive converters
    if (primitiveConverters.has(type)) {
        return primitiveConverters.get(type)!(value);
    }
    
    return convertTypesOnInstance(value);
};

const deserializeValueFromType = (type: Constructor, value: any) => {
    // If it's a ConceptAs type, instantiate it with the value
    if (isConceptAs(type)) {
        const valueType = (type as Constructor & { valueType?: Constructor }).valueType;
        return new type(valueType ? deserializeValueFromType(valueType, value) : value);
    }
    
    // Check if there's a registered converter
    const converter = converterFor(type);
    if (converter) {
        return converter.read(value);
    }
    
    // Check primitive serializers
    if (primitiveSerializers.has(type)) {
        return primitiveSerializers.get(type)!(value);
    }
    
    return JsonSerializer.deserialize(type, JSON.stringify(value));
};

const deserializeValueFromField = (field: Field, value: any) => {
    if (value === null || value === undefined) return value;

    if (isValueMap(field.type)) {
        return deserializeValueMapFromField(field, value);
    }

    // If it's a ConceptAs type, instantiate it with the value
    if (isConceptAs(field.type)) {
        return deserializeValueFromType(field.type, value);
    }

    // Check if there's a registered converter
    const converter = converterFor(field.type);
    if (converter) {
        return converter.read(value);
    }
    
    // Check primitive serializers
    if (primitiveSerializers.has(field.type)) {
        return primitiveSerializers.get(field.type)!(value);
    }

    // A derived type of Map or Set is written as an object, so it is resolved before the entries are read.
    const type = resolveFieldType(field, value);
    if (isNativeCollection(type)) {
        return deserializeNativeCollection(field, value);
    }
    
    return JsonSerializer.deserialize(type, JSON.stringify(value));
};

const elementFieldFor = (field: Field, elementType: Constructor): Field =>
    new Field(field.name, elementType, false, field.derivatives, []);

const resolveFieldType = (field: Field, value: any): Constructor => {
    const derivedTypeId = value[JsonSerializer.DerivedTypeIdProperty];
    if (!derivedTypeId) {
        return field.type;
    }

    const candidates = [...field.derivatives, ...DerivedType.getDerivedTypesFor(field.type)];
    return candidates.find(_ => DerivedType.get(_) === derivedTypeId) || field.type;
};

const toStringMapKeyTypes = new Set<string>(['number', 'boolean', 'bigint']);

const serializeMapKey = (key: any): string => {
    if (key === undefined || key === null) {
        return '';
    }

    if (typeof key === 'string') {
        return key;
    }

    if (toStringMapKeyTypes.has(typeof key)) {
        return key.toString();
    }

    if (key instanceof Date) {
        return serializeDateMapKey(key);
    }

    // Guid, DateOnly, TimeOnly and TimeSpan keys are their plain canonical strings, as a C# dictionary
    // writes them, rather than the quoted JSON string the generic path would produce.
    if (plainStringMapKeyTypes.has(declaredTypeKey(key.constructor) ?? '')) {
        return key.toString();
    }

    return JsonSerializer.serialize(key);
};

const plainStringMapKeyTypes = new Map<string, { name: string; parse: (text: string) => any }>([
    [guidTypeKey, {
        name: 'Guid',
        parse: text => {
            if (!Guid.isGuid(text)) {
                throw new Error('Not a Guid.');
            }
            return Guid.parse(text);
        }
    }],
    [dateOnlyTypeKey, { name: 'DateOnly', parse: DateOnly.parse }],
    [timeOnlyTypeKey, { name: 'TimeOnly', parse: TimeOnly.parse }],
    [timeSpanTypeKey, { name: 'TimeSpan', parse: TimeSpan.parse }]
]);

const unquoteLegacyMapKey = (key: string): string =>
    // Keys written before the plain form was adopted carry the JSON quotes of an embedded string.
    key.length >= 2 && key.startsWith('"') && key.endsWith('"') ? key.slice(1, -1) : key;

const readPlainStringMapKey = (name: string, parse: (text: string) => any, key: string): any => {
    try {
        return parse(unquoteLegacyMapKey(key));
    } catch {
        throw new Error(`The map key '${key}' is not a valid ${name}.`);
    }
};

const readConvertedMapKey = (converter: JsonConverter, key: string): any => {
    const value = converter.read(key);
    return converter.constructor === DateJsonConverter ? preserveDateMapKey(value, key) : value;
};

const deserializeMapKey = (keyType: Constructor, key: string): any => {
    if (keyType === String) {
        return key;
    }

    if (keyType === Number) {
        return Number(key);
    }

    if (keyType === Boolean) {
        return key.toLowerCase() === 'true';
    }

    const plainKeyType = plainStringMapKeyTypes.get(declaredTypeKey(keyType) ?? '');
    if (plainKeyType) {
        return readPlainStringMapKey(plainKeyType.name, plainKeyType.parse, key);
    }

    // Check if there's a converter for this type
    const converter = converterFor(keyType);
    if (converter) {
        return readConvertedMapKey(converter, key);
    }

    return JsonSerializer.deserialize(keyType, key);
};

const deserializeMapValue = (valueType: Constructor | undefined, value: any): any => {
    if (value === null || value === undefined) return value;

    if (!valueType) {
        return value;
    }

    // A map value is an ordinary value of its declared type, so read it the way any other value of that
    // type is read. Resolving it here instead left out the concept and primitive cases, and the
    // primitive one lost data without a sound: a string value went through JsonSerializer.deserialize,
    // which built an empty String object because a primitive has no fields to populate.
    return deserializeValueFromType(valueType, value);
};

const deserializeValueMapFromField = (field: Field, value: any): ValueMap<any, any> => {
    const valueMap = new ValueMap<any, any>();
    const keyType = field.genericArguments[0];
    const valueType = field.genericArguments[1];

    if (!value || !keyType) {
        return valueMap;
    }

    for (const key of Object.keys(value)) {
        const deserializedKey = deserializeMapKey(keyType, key);
        const deserializedValue = deserializeMapValue(valueType, value[key]);
        valueMap.set(deserializedKey, deserializedValue);
    }

    return valueMap;
};

const isTypeOrDerivedFrom = (type: Constructor, base: Constructor): boolean =>
    type === base || type.prototype instanceof base;

// A type deriving from Map or Set that declares fields or a derived type identifier has always been written
// and read as an object with those, and stored payloads hold that shape.
const hasObjectShape = (type: Constructor): boolean =>
    Fields.getFieldsForType(type).length > 0 || !!DerivedType.get(type);

/**
 * Checks whether a type is a native Map or Set, or derives from one without declaring fields of its own.
 * @param {Constructor} type The type to check.
 * @returns {boolean} True when the entries of the type are its data, rather than its properties.
 */
const isNativeCollection = (type: Constructor): boolean =>
    (isTypeOrDerivedFrom(type, Map as Constructor) || isTypeOrDerivedFrom(type, Set as Constructor)) && !hasObjectShape(type);

const isEmptyObject = (value: any): boolean =>
    typeof value === 'object' && !Array.isArray(value) && Object.keys(value).length === 0;

const deserializeNativeCollection = (field: Field, value: any): any =>
    isTypeOrDerivedFrom(field.type, Map as Constructor)
        ? deserializeNativeMap(field, value)
        : deserializeNativeSet(field, value);

const deserializeNativeMap = (field: Field, value: any): Map<any, any> => {
    if (typeof value !== 'object' || Array.isArray(value)) {
        throw new Error(`The Map '${field.name}' can only be read from a JSON object.`);
    }

    const [keyType, valueType] = field.genericArguments;
    const valueField = valueType && elementFieldFor(field, valueType);
    const map = new field.type() as Map<any, any>;
    for (const [key, mapValue] of Object.entries(value)) {
        // Without a declared type there is nothing to convert to, so the key stays the text it was written as.
        map.set(
            keyType ? deserializeMapKey(keyType, key) : key,
            valueField ? deserializeValueFromField(valueField, mapValue) : mapValue);
    }

    return map;
};

const deserializeNativeSet = (field: Field, value: any): Set<any> => {
    const set = new field.type() as Set<any>;

    // Earlier versions wrote every Set as an empty object, so stored payloads can still hold one.
    if (isEmptyObject(value)) {
        return set;
    }

    if (!Array.isArray(value)) {
        throw new Error(`The Set '${field.name}' can only be read from a JSON array.`);
    }

    const elementType = field.genericArguments[0];
    const elementField = elementType && elementFieldFor(field, elementType);
    for (const element of value) {
        set.add(elementField ? deserializeValueFromField(elementField, element) : element);
    }

    return set;
};

const serializeNativeMapKey = (key: any): string => {
    if (key === undefined || key === null || typeof key === 'symbol' || typeof key === 'function') {
        throw new Error(`A Map with the key '${String(key)}' cannot be written as JSON, because the key has no text form.`);
    }

    const text: string | undefined = serializeMapKey(key);
    if (text === undefined) {
        throw new Error('A Map cannot be written as JSON, because the converter for the type of one of its keys returned nothing.');
    }

    return text;
};

const convertNativeCollection = (collection: Map<any, any> | Set<any>): any =>
    collection instanceof Map ? convertNativeMap(collection) : [...collection].map(convertPropertyValue);

const convertNativeMap = (map: Map<any, any>): any => {
    const converted = new Map<string, any>();
    for (const [key, value] of map) {
        const text = serializeNativeMapKey(key);
        // Keys that differ in the Map can share a text, such as 1 and '1'. A JSON object holds one of them,
        // so writing on would lose the other without a sound.
        if (converted.has(text)) {
            throw new Error(`A Map with more than one key written as '${text}' cannot be written as JSON, because only one of the entries would be kept.`);
        }
        converted.set(text, convertPropertyValue(value));
    }

    return Object.fromEntries(converted);
};

// Only a function can be registered as a derived type. An object without a prototype has no constructor,
// and a key named 'constructor' can hold any value.
const getRegisteredDerivedTypeId = (instance: any) => {
    const constructor = instance.constructor;
    return typeof constructor === 'function' ? DerivedType.get(constructor) : undefined;
};

const convertTypesOnInstance = (instance: any) => {
    if (instance === null || instance === undefined) return instance;

    // A concept unwraps to its underlying value wherever it is reached, not only when it is reached
    // through a declared field. An array element and a map value arrive here rather than at
    // serializeValueForType, and without this they were written as the object a concept happens to be -
    // {"value": ...} where the receiver declared the underlying type.
    if (isConceptAs(instance.constructor)) {
        return serializeValueForType(instance.constructor as Constructor, instance);
    }

    // Check if there's a converter for this type
    if (converterFor(instance.constructor)) {
        return serializeValueForType(instance.constructor, instance);
    }
    
    // Check primitive converters
    if (primitiveConverters.has(instance.constructor)) {
        return primitiveConverters.get(instance.constructor)!(instance);
    }

    // Only an array that is a property value is mapped before it gets here. One at the root, in another
    // array or in a ValueMap would otherwise be written as an object with its indexes and its length.
    if (Array.isArray(instance)) {
        return instance.map(convertTypesOnInstance);
    }

    // The entries of a native Map or Set are not properties, so the property loop below would write {}.
    if (instance instanceof Map || instance instanceof Set) {
        if (isNativeCollection(instance.constructor as Constructor)) {
            return convertNativeCollection(instance);
        }

        if (instance.size > 0) {
            throw new Error(`The entries of a '${instance.constructor.name}' cannot be written as JSON, because the type declares fields or a derived type identifier and is written as an object with those.`);
        }
    }

    const properties = Object.getOwnPropertyNames(instance);
    const converted: any = {};

    // Emit the polymorphic type discriminator, preferring the registered type for the instance's
    // constructor and falling back to a discriminator preserved on the instance itself (e.g. a value
    // that was deserialized before its concrete type could be resolved). This keeps '_derivedTypeId'
    // flowing through serialization transparently — the caller never has to manage it — and is the
    // mirror of preserving it on deserialization.
    const derivedTypeId = getRegisteredDerivedTypeId(instance) ?? instance[JsonSerializer.DerivedTypeIdProperty];
    if (derivedTypeId) {
        converted[JsonSerializer.DerivedTypeIdProperty] = derivedTypeId;
    }
    properties.forEach(property => {
        // The discriminator is handled above as a meta-property; never treat it as a data field.
        if (property === JsonSerializer.DerivedTypeIdProperty) return;
        setDataProperty(converted, property, convertPropertyValue(instance[property]));
    });

    return converted;
};

const convertPropertyValue = (value: any): any => {
    if (value === undefined || value === null) {
        return value;
    }

    if (Array.isArray(value)) {
        return value.map(convertTypesOnInstance);
    }

    // An object without a prototype is an ordinary object.
    const prototype = Object.getPrototypeOf(value) ?? Object.prototype;
    return serializeValueForType(prototype.constructor, value);
};

// Initialize ValueMapJsonConverter with helper functions to avoid circular dependencies
// Must be done after serializeMapKey and convertTypesOnInstance are defined
ValueMapJsonConverter.setHelpers(serializeMapKey, convertTypesOnInstance);

/**
 * Represents a serializer for JSON.
 */
export class JsonSerializer {
    static readonly DerivedTypeIdProperty: string = "_derivedTypeId";

    /**
     * Register a converter for the type it declares through its `type` property.
     * @param {JsonConverter} converter The converter to register.
     * @remarks
     * The converter is used for both directions - `read` on the way in, `write` on the way out - and
     * takes the place of any converter already registered for the same type, including the built-in
     * ones. Replacing a built-in changes the payloads the application produces and consumes, which is
     * the caller's to decide; nothing here second-guesses it.
     *
     * Two shapes resolve ahead of the converters, so a converter registered for them is not reached:
     *
     * - A type deriving from `ConceptAs` is unwrapped to its underlying value in both directions, and
     *   converted as that value's type. Register for the underlying type to reach a concept.
     * - A `ValueMap` is read back from the declaring field's generic arguments rather than through a
     *   converter. Note the asymmetry: writing a `ValueMap` *does* go through the registered converter,
     *   so replacing that one changes only the outbound half.
     * - A `Guid`, `DateOnly`, `TimeOnly` or `TimeSpan` used as a `ValueMap` key always uses the plain
     *   canonical string form and bypasses any registered converter for that type, so that keys stay
     *   compatible with C# dictionaries.
     */
    static registerConverter(converter: JsonConverter): void {
        registerConverterFor(converter);
    }

    /**
     * Serialize with strong type information.
     * @param {*} value The value to serialize.
     * @returns A JSON string.
     */
    static serialize(value: any): string {
        const converted = convertTypesOnInstance(value);
        return JSON.stringify(converted);
    }

    /**
     * Deserialize a JSON string to the specific type.
     * @param {Constructor} targetType Type to deserialize to.
     * @param {string} json Actual JSON to deserialize.
     * @returns An instance of the target type.
     */
    static deserialize<TResult extends object>(targetType: Constructor<TResult>, json: string): TResult {
        const parsed = JSON.parse(json);
        return this.deserializeFromInstance<TResult>(targetType, parsed);
    }

    /**
     * Deserialize a array JSON string to an array of the specific instance type.
     * @param {Constructor} targetType Type to deserialize to.
     * @param {string} json Actual JSON to deserialize.
     * @returns An array of instances of the target type.
     */
    static deserializeArray<TResult extends object>(targetType: Constructor<TResult>, json: string): TResult[] {
        const parsed = JSON.parse(json);
        return this.deserializeArrayFromInstance(targetType, parsed);
    }

    /**
     * Deserialize an any instance to a specific instance type.
     * Fields with an undefined input value keep their constructor defaults, except collections,
     * which become empty arrays. Explicit null values override defaults.
     * @param {Constructor} targetType Type to deserialize to.
     * @param {*} instance Actual instance to deserialize.
     * @returns An instance of the target type.
     */
    static deserializeFromInstance<TResult extends object>(targetType: Constructor<TResult>, instance: any): TResult {
        const fields = Fields.getFieldsForType(targetType as Constructor);

        if (converterFor(targetType) || isConceptAs(targetType)) {
            return deserializeValueFromType(targetType, instance);
        }

        // Without a declared element type there is nothing to convert the elements to.
        if ((targetType as Constructor) === Array && fields.length === 0 && Array.isArray(instance)) {
            return instance as TResult;
        }

        if (isNativeCollection(targetType as Constructor)) {
            return deserializeNativeCollection(new Field(targetType.name, targetType as Constructor, false, [], []), instance);
        }

        const deserialized = new targetType();
        for (const field of fields) {
            let value = instance[field.name];
            if (value !== undefined && value !== null) {
                if (field.type === Array) {
                    const elementType = field.genericArguments[0];
                    if (elementType) {
                        const elementField = elementFieldFor(field, elementType);
                        value = value.map(_ => deserializeValueFromField(elementField, _));
                    }
                } else if (field.enumerable) {
                    value = value.map(_ => deserializeValueFromField(field, _));
                } else {
                    value = deserializeValueFromField(field, value);
                }
            } else if ((field.enumerable || field.type === Array) && value === undefined) {
                // A collection that is absent from the payload deserializes to an empty one rather than to
                // undefined. The declared type says the field is an array, and a producer that leaves an
                // empty collection out - which the Chronicle sink does deliberately, so that a parallel
                // replay cannot overwrite children a sibling event already wrote - would otherwise hand back
                // a value contradicting its own type, putting a null guard on every reader of every
                // collection. An explicit null is left alone: that is the producer saying "no collection"
                // rather than "an empty one".
                value = [];
            } else if (value === undefined) {
                continue;
            }

            deserialized[field.name] = value;
        }

        // Preserve the polymorphic type discriminator so it is never lost across (de)serialization
        // layers. '_derivedTypeId' is not a declared field, so it is otherwise dropped here — and a
        // derived value whose concrete type could not be resolved (e.g. its type was not yet
        // registered) would then have no discriminator left to re-resolve or round-trip with, and
        // would serialize back with no type information at all.
        const derivedTypeId = instance[JsonSerializer.DerivedTypeIdProperty];
        if (derivedTypeId !== undefined && derivedTypeId !== null) {
            (deserialized as Record<string, unknown>)[JsonSerializer.DerivedTypeIdProperty] = derivedTypeId;
        }

        if ((targetType as Constructor) == Object) {
            const objectFields = Object.keys(instance).filter((value) => {
                return !fields.some(_ => _.name == value);
            });

            for (const field of objectFields) {
                setDataProperty(deserialized as Record<string, unknown>, field, instance[field]);
            }
        }

        return deserialized;
    }

    /**
     * Deserialize an array of any instances to an array of specific instance types.
     * @param {Constructor} targetType Type to deserialize to.
     * @param {instances} instances Actual instances to deserialize.
     * @returns An array of instances of the target type.
     */
    static deserializeArrayFromInstance<TResult extends object>(targetType: Constructor<TResult>, instances: any): TResult[] {
        const deserialized: TResult[] = [];

        for (const instance of instances) {
            deserialized.push(this.deserializeFromInstance<TResult>(targetType, instance));
        }

        return deserialized;
    }
}
