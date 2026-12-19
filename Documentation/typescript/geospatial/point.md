---
description: Create and use a TypeScript Point, a single longitude and latitude location, for addresses, landmarks and device positions.
---
# Point

## What is a Point?

A `Point` is one geographic location, defined by a longitude and a latitude. Use it for discrete locations such as addresses, landmarks and device positions. For a path or an area, use a [LineString](linestring.md) or a [Polygon](polygon.md).

- **Longitude** (east-west position) normally ranges from -180 to 180 degrees.
- **Latitude** (north-south position) normally ranges from -90 to 90 degrees.

`Point` is a small class with two `number` properties, `longitude` and `latitude`, and a `toJSON()` method. It does not check those ranges, and it has no distance, bearing, equality or containment methods. Do that math with a geospatial library of your choice.

## Creating a Point

Longitude is the first argument and latitude the second. This is the opposite of the "latitude, longitude" order that many map tools display, so check the order when you copy coordinates from one:

```typescript
import { Point } from '@cratis/fundamentals';

const location = new Point(10.5, 20.3);

console.log(location.longitude); // 10.5
console.log(location.latitude);  // 20.3
```

Because the constructor does not validate, `new Point(200, 100)` is accepted. If your data can be out of range, check it before you create the `Point`.

## Using Points in classes

Declare a Point property with `@field(Point)` so the serializer knows its type:

```typescript
import { Point, field } from '@cratis/fundamentals';

class Location {
    @field(String)
    name!: string;

    @field(Point)
    position!: Point;
}

const office = new Location();
office.name = 'Headquarters';
office.position = new Point(10.7522, 59.9139); // Oslo, Norway
```

## Changing a Point

The properties are mutable. To keep the original, create a new Point from its values:

```typescript
const location = new Point(10.5, 20.3);
const adjusted = new Point(location.longitude + 0.1, location.latitude + 0.1);
```

Two Points are separate objects even when their coordinates match, so `===` compares identity. Compare `longitude` and `latitude` yourself.

## Serialization

`JsonSerializer` has a built-in `PointJsonConverter` that reads and writes a GeoJSON `Point` geometry, with coordinates in longitude, latitude order:

```typescript
import { Point, JsonSerializer } from '@cratis/fundamentals';

const json = JsonSerializer.serialize(new Point(10.5, 20.3));
// {"type":"Point","coordinates":[10.5,20.3]}

const point = JsonSerializer.deserialize(Point, json);
```

`point.toJSON()` returns the same object, so `JSON.stringify(point)` also produces GeoJSON.

Reading throws an `Error` when the value is `null` or `undefined`, when `type` is not `"Point"`, or when `coordinates` is missing or does not have two elements. It does not check that the elements are numbers or that they are in range. See [Geospatial Serialization](../serialization/geospatial.md) for the other geometry types.
