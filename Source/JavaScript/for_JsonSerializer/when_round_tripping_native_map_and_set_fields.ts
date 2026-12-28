// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ConceptAs } from '../ConceptAs';
import { Guid } from '../Guid';
import { JsonSerializer } from '../JsonSerializer';
import { derivedType } from '../derivedTypeDecorator';
import { field } from '../fieldDecorator';

class Identifier extends ConceptAs<string> { }

class Shape { }

@derivedType('0a1c36a4-8d5c-4f0b-a4cf-7f1d6f1f3c1e')
class Circle extends Shape {
    @field(Number)
    radius!: number;
}

class Tags extends Set<string> { }

class Model {
    @field(Map, { genericArguments: [Guid, Date] })
    dates!: Map<Guid, Date>;

    @field(Map, { genericArguments: [Number, Identifier] })
    identifiers!: Map<number, Identifier>;

    @field(Map, { genericArguments: [Identifier, String] })
    byConcept!: Map<Identifier, string>;

    @field(Set, { genericArguments: [Guid] })
    guids!: Set<Guid>;

    @field(Set, { genericArguments: [Shape], derivatives: [Circle] })
    shapes!: Set<Shape>;

    @field(Map, { genericArguments: [String, Array] })
    lists!: Map<string, number[]>;

    @field(Map)
    untypedMap!: Map<string, unknown>;

    @field(Set)
    untypedSet!: Set<unknown>;

    @field(Tags, { genericArguments: [String] })
    tags!: Tags;

    @field(Set, { genericArguments: [String] })
    absent: Set<string> = new Set(['default']);

    @field(Map, { genericArguments: [String, String] })
    nothing: Map<string, string> | null = null;
}

describe('when round tripping native map and set fields', () => {
    const guid = Guid.parse('f0fa7c5e-9f7b-4688-8851-e0b6eeebe28b');
    const date = new Date('2022-10-07T15:51:00.000Z');
    const circle = new Circle();
    circle.radius = 3;

    const model = new Model();
    model.dates = new Map([[guid, date]]);
    model.identifiers = new Map([[1, new Identifier('a')]]);
    model.byConcept = new Map([[new Identifier('a'), 'b']]);
    model.guids = new Set([guid]);
    model.shapes = new Set([circle]);
    model.lists = new Map([['a', [1, 2]]]);
    model.untypedMap = new Map([['a', 1]]);
    model.untypedSet = new Set([1, 'a']);
    model.tags = new Tags(['a']);
    delete (model as Partial<Model>).absent;

    const read = JsonSerializer.deserialize(Model, JsonSerializer.serialize(model));

    it('should read well-known types as map keys and values', () => {
        const [key, value] = [...read.dates][0];
        key.should.be.instanceof(Guid);
        key.toString().should.equal(guid.toString());
        value.getTime().should.equal(date.getTime());
    });
    it('should read number keys and concept values', () => read.identifiers.get(1)!.should.deep.equal(new Identifier('a')));
    it('should read concept keys', () => [...read.byConcept].should.deep.equal([[new Identifier('a'), 'b']]));
    it('should read well-known types as set elements', () => {
        const [element] = [...read.guids];
        element.should.be.instanceof(Guid);
        element.toString().should.equal(guid.toString());
    });
    it('should read set elements as their derived type', () => {
        const [element] = [...read.shapes];
        element.should.be.instanceof(Circle);
        (element as Circle).radius.should.equal(3);
    });
    it('should read arrays as map values', () => [...read.lists].should.deep.equal([['a', [1, 2]]]));
    it('should keep the entries of a map without declared types', () => [...read.untypedMap].should.deep.equal([['a', 1]]));
    it('should keep the elements of a set without a declared type', () => [...read.untypedSet].should.deep.equal([1, 'a']));
    it('should read a type deriving from a set', () => {
        read.tags.should.be.instanceof(Tags);
        [...read.tags].should.deep.equal(['a']);
    });
    it('should keep the default of an absent set', () => [...read.absent].should.deep.equal(['default']));
    it('should keep null', () => (read.nothing === null).should.be.true);
});
