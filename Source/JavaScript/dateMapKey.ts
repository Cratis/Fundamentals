// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const preciseMapKey = Symbol.for('@cratis/fundamentals.preciseDateMapKey');
const isoDateWithExtraPrecision = /^(?:\d{4}|[+-]\d{6})-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}(\d+)(?:Z|[+-]\d{2}:\d{2})?$/;

type PreciseMapKey = {
    readonly text: string;
    readonly milliseconds: number;
    readonly subMilliseconds: string;
};

type DateWithMapKey = Date & { readonly [preciseMapKey]?: PreciseMapKey };

export const preserveDateMapKey = (date: Date, text: string): Date => {
    const subMilliseconds = isoDateWithExtraPrecision.exec(text)?.[1].replace(/0+$/, '');
    const milliseconds = date.getTime();
    if (subMilliseconds && Number.isFinite(milliseconds)) {
        Object.defineProperty(date, preciseMapKey, { value: { text, milliseconds, subMilliseconds } });
    }

    return date;
};

const getPreciseDateMapKey = (date: DateWithMapKey): PreciseMapKey | undefined => {
    const key = date[preciseMapKey];
    // A Date is mutable. Only use the retained precision while its instant still matches.
    return key?.milliseconds === date.getTime() ? key : undefined;
};

export const serializeDateMapKey = (date: Date): string => getPreciseDateMapKey(date)?.text ?? date.toISOString();

export const comparePreciseDateMapKeys = (first: object, second: object): boolean | undefined => {
    if (!(first instanceof Date && second instanceof Date)) return undefined;

    const firstKey = getPreciseDateMapKey(first);
    const secondKey = getPreciseDateMapKey(second);
    if (!firstKey && !secondKey) return undefined;

    return first.getTime() === second.getTime() && firstKey?.subMilliseconds === secondKey?.subMilliseconds;
};
