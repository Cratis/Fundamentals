---
title: Point coordinates in Cratis Fundamentals for .NET
description: Cratis Fundamentals Point represents a geographic location in .NET using longitude and latitude, with converters for GeoJSON serialization.
---

## What is a Point?

A `Point` is one geographic location, defined by a longitude and a latitude. Use it for discrete locations such as addresses, landmarks and device positions. For a path or an area, use a [LineString](linestring.md) or a [Polygon](polygon.md).

- **Longitude** (east-west position) normally ranges from -180 to 180 degrees.
- **Latitude** (north-south position) normally ranges from -90 to 90 degrees.

`Point` is a positional record, `record Point(double Longitude, double Latitude)`, in the `Cratis.Geospatial` namespace. It stores the two numbers and does nothing else: it does not check those ranges, and it has no distance, bearing or containment methods. Do that math with a geospatial library of your choice.

## Creating a Point

Longitude is the first argument and latitude the second. This is the opposite of the "latitude, longitude" order that many map tools display, so check the order when you copy coordinates from one:

```csharp
using Cratis.Geospatial;

var location = new Point(10.5, 20.3);
Console.WriteLine($"Longitude: {location.Longitude}"); // 10.5
Console.WriteLine($"Latitude: {location.Latitude}");   // 20.3
```

Because the type does not validate, `new Point(200, 100)` is accepted. If your data can be out of range, check it before you create the `Point`.

## Using Points in models

Points work as properties in domain models and records:

```csharp
using Cratis.Geospatial;

var office = new Location(
    "Headquarters",
    new Point(10.7522, 59.9139) // Oslo, Norway
);

public record Location(
    string Name,
    Point Position
);
```

## Comparing and changing a Point

A `Point` is a record, so two points with the same longitude and latitude are equal, and you create a changed copy with `with`. You can also deconstruct it:

```csharp
var a = new Point(10.5, 20.3);
var b = new Point(10.5, 20.3);
Console.WriteLine(a == b); // True

var moved = a with { Longitude = a.Longitude + 0.1 };
var (longitude, latitude) = moved;
```

Equality compares the `double` values exactly, so points computed through different arithmetic can differ in the last digits.

## Serialization

`Cratis.Json.Globals.JsonSerializerOptions` includes `PointJsonConverter`, which writes a GeoJSON `Point` geometry with coordinates in longitude, latitude order:

```csharp
using System.Text.Json;
using Cratis.Json;

var json = JsonSerializer.Serialize(new Point(10.5, 20.3), Globals.JsonSerializerOptions);
// {"type":"Point","coordinates":[10.5,20.3]}

var point = JsonSerializer.Deserialize<Point>(json, Globals.JsonSerializerOptions);
```

The converter is not attached to the type. With other `JsonSerializerOptions`, `System.Text.Json` serializes `Point` as a plain object with `Longitude` and `Latitude` properties, which is not GeoJSON.

Reading throws a `JsonException` when the JSON is not an object, when `type` is not `"Point"`, or when `coordinates` does not hold exactly two numbers. It does not check the coordinate ranges. See [Geospatial Serialization](../serialization/geospatial.md) for manual converter configuration and the other geometry types.
