// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { typeKey } from './typeKey';

import { field } from './fieldDecorator';

const timeSpanRegex = /^(-)?(?:(\d+)\.)?(\d{1,2}):(\d{2}):(\d{2})(?:\.(\d{1,7}))?$/;
const ticksPerDay = 864000000000n;
const ticksPerHour = 36000000000n;
const ticksPerMinute = 600000000n;
const ticksPerSecond = 10000000n;
const parsedTicks = new WeakMap<TimeSpan, bigint>();

const exactParts = (absTicks: bigint) => ({
    days: Number(absTicks / ticksPerDay),
    hours: Number((absTicks / ticksPerHour) % 24n),
    minutes: Number((absTicks / ticksPerMinute) % 60n),
    seconds: Number((absTicks / ticksPerSecond) % 60n),
    fractionalTicks: Number(absTicks % ticksPerSecond)
});

const numericParts = (absTicks: number) => ({
    days: Math.floor(absTicks / Number(ticksPerDay)),
    hours: Math.floor((absTicks / Number(ticksPerHour)) % 24),
    minutes: Math.floor((absTicks / Number(ticksPerMinute)) % 60),
    seconds: Math.floor((absTicks / Number(ticksPerSecond)) % 60),
    fractionalTicks: absTicks % Number(ticksPerSecond)
});

/**
 * Represents a time interval.
 */
export class TimeSpan {
    static readonly [typeKey] = 'TimeSpan';

   
    @field(Number)
    ticks!: number;

    @field(Number)
    days!: number;

    @field(Number)
    hours!: number;

    @field(Number)
    milliseconds!: number;

    @field(Number)
    microseconds!: number;

    @field(Number)
    nanoseconds!: number;

    @field(Number)
    minutes!: number;

    @field(Number)
    seconds!: number;

    @field(Number)
    totalDays!: number;

    @field(Number)
    totalHours!: number;

    @field(Number)
    totalMilliseconds!: number;

    @field(Number)
    totalMicroseconds!: number;

    @field(Number)
    totalNanoseconds!: number;

    @field(Number)
    totalMinutes!: number;

    @field(Number)
    totalSeconds!: number;

    /**
     * Parses a C# compatible TimeSpan string and returns a TimeSpan instance.
     * The string format should match: [-][d.]hh:mm:ss[.fffffff]
     * @param {string} value String representation of TimeSpan.
     * @returns {TimeSpan} A TimeSpan instance with all properties populated.
     * @throws {Error} If the string format is invalid or hours, minutes or seconds are out of range, as C# rejects it.
     */
    static parse(value: string): TimeSpan {
        const match = timeSpanRegex.exec(value);
        if (match === null) {
            throw new Error(`Invalid TimeSpan format: ${value}`);
        }

        const isNegative = match[1] === '-';
        const days = match[2] ? parseInt(match[2], 10) : 0;
        const hours = parseInt(match[3], 10);
        const minutes = parseInt(match[4], 10);
        const seconds = parseInt(match[5], 10);

        if (hours > 23) {
            throw new Error(`Invalid TimeSpan: hours ${hours} is out of range 0-23 in '${value}'`);
        }

        if (minutes > 59) {
            throw new Error(`Invalid TimeSpan: minutes ${minutes} is out of range 0-59 in '${value}'`);
        }

        if (seconds > 59) {
            throw new Error(`Invalid TimeSpan: seconds ${seconds} is out of range 0-59 in '${value}'`);
        }

        const maxDays = 10675199;
        if (days > maxDays) {
            throw new Error(`Invalid TimeSpan: days ${days} is out of range 0-${maxDays} in '${value}'`);
        }

        const fractionalSeconds = match[6] ? match[6].padEnd(7, '0') : '0000000';

        const absTicks = BigInt(days) * ticksPerDay + BigInt(hours) * ticksPerHour +
            BigInt(minutes) * ticksPerMinute + BigInt(seconds) * ticksPerSecond + BigInt(fractionalSeconds);

        // TimeSpan.MaxValue is 10675199.02:48:05.4775807 and MinValue one tick further on the negative side.
        if (absTicks > (isNegative ? 9223372036854775808n : 9223372036854775807n)) {
            throw new Error(`Invalid TimeSpan: '${value}' is outside the range a TimeSpan can hold`);
        }

        const sign = isNegative ? -1 : 1;
        const timeSpan = new TimeSpan();
        parsedTicks.set(timeSpan, isNegative ? -absTicks : absTicks);
        timeSpan.ticks = Number(absTicks) * sign;

        const parts = exactParts(absTicks);
        timeSpan.days = parts.days * sign;
        timeSpan.hours = parts.hours;
        timeSpan.minutes = parts.minutes;
        timeSpan.seconds = parts.seconds;
        timeSpan.milliseconds = Math.floor(parts.fractionalTicks / 10000);
        timeSpan.microseconds = Math.floor(parts.fractionalTicks / 10) % 1000;
        timeSpan.nanoseconds = (parts.fractionalTicks % 10) * 100;
        timeSpan.totalDays = timeSpan.ticks / Number(ticksPerDay);
        timeSpan.totalHours = timeSpan.ticks / Number(ticksPerHour);
        timeSpan.totalMinutes = timeSpan.ticks / Number(ticksPerMinute);
        timeSpan.totalSeconds = timeSpan.ticks / Number(ticksPerSecond);
        timeSpan.totalMilliseconds = timeSpan.ticks / 10000;
        timeSpan.totalMicroseconds = timeSpan.ticks / 10;
        timeSpan.totalNanoseconds = timeSpan.ticks * 100;

        return timeSpan;
    }

    /**
     * Converts the TimeSpan to a C# compatible string format.
     * Returns the TimeSpan in format: [-][d.]hh:mm:ss[.fffffff]
     * @returns {string} C# compatible TimeSpan string representation.
     */
    toString(): string {
        const isNegative = this.ticks < 0;
        // Retain exact parsed ticks without changing the public, writable numeric ticks property.
        const exact = parsedTicks.get(this);
        const { days, hours, minutes, seconds, fractionalTicks } = exact !== undefined && Number(exact) === this.ticks
            ? exactParts(isNegative ? -exact : exact)
            : numericParts(Math.abs(this.ticks));

        const parts: string[] = [];

        if (isNegative) {
            parts.push('-');
        }

        if (days > 0) {
            parts.push(`${days}.`);
        }

        parts.push(`${hours.toString().padStart(2, '0')}:`);
        parts.push(`${minutes.toString().padStart(2, '0')}:`);
        parts.push(`${seconds.toString().padStart(2, '0')}`);

        if (fractionalTicks > 0) {
            const fractionalStr = fractionalTicks.toString().padStart(7, '0').replace(/0+$/, '');
            parts.push(`.${fractionalStr}`);
        }

        return parts.join('');
    }

    /**
     * Converts the TimeSpan to a JSON string that works in JSON serialization.
     * Returns the TimeSpan in C# compatible format: [-][d.]hh:mm:ss[.fffffff]
     * @returns {string} C# compatible TimeSpan string representation.
     */
    toJSON(): string {
        return this.toString();
    }
}
