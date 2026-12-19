---
title: ValueMap Serialization
description: Serialize and deserialize ValueMap with JsonSerializer so complex dictionary keys from the backend come back as typed keys.
---
This page describes how `ValueMap<TKey, TValue>` is serialized and deserialized with `JsonSerializer`.

For general `ValueMap` behavior and API, see [ValueMap](../value_map.md).

## Why This Matters

When dictionaries with complex keys are serialized from the backend, key objects are represented as JSON property names. During frontend deserialization, you often create new key instances for lookups, which do not match by reference.

`ValueMap` with `JsonSerializer` and `@field` metadata ensures these entries are reconstructed as typed keys and values.

## Field Metadata and Generic Arguments

To deserialize a `ValueMap` with typed keys and typed values, provide generic arguments through the `@field` decorator options:

```typescript
import { field, ValueMap } from '@cratis/fundamentals';

class AccountKey {
    @field(String)
    tenant!: string;
}

class AccountSummary {
    @field(Number)
    balance!: number;
}

class Projection {
    @field(ValueMap, { genericArguments: [AccountKey, AccountSummary] })
    accounts!: ValueMap<AccountKey, AccountSummary>;
}
```

## Behavior

- Keys are deserialized using the first generic argument.
- Values are deserialized using the second generic argument, the same way a value of that type is read
  anywhere else — so `String`, `Number` and `Boolean` come back as primitives, a `ConceptAs` type comes
  back wrapped, and a type with a registered converter goes through it.
- A `Guid`, `DateOnly`, `TimeOnly` or `TimeSpan` key is written as its plain canonical string, as a C# dictionary writes it, and read back as that type. Keys written with surrounding JSON quotes by earlier versions are still read. A key that is not a valid value of the type throws an `Error`.
- Lookup with a new key instance works when key content is equal.
- With the built-in `Date` converter, ISO keys that differ below a millisecond remain distinct and retain their precision when written back. The keys are still `Date` instances. Use the keys returned by `entries()` to look up sub-millisecond instants; a new `Date` cannot represent that precision.

> [!NOTE]
> A `ConceptAs` **key** is written as the JSON text of its underlying value, so a string concept
> `'abc'` becomes the property name `"abc"` including the quotes. On read, the key is parsed as JSON and
> wrapped in the concept type, so the value is preserved. When the underlying value needs its own
> conversion, such as a `Guid`, declare it on the concept with `static readonly valueType = Guid;`.
> A key that is not valid JSON text, such as an unquoted string written by another serializer, fails to
> parse. In that case, use the underlying type as the key, or a class with `@field`-decorated properties.

## Example

This continuation uses the imports and decorated `AccountKey`, `AccountSummary` and `Projection` declarations above. The payload represents the account key as a JSON property name; deserialization reconstructs the key and summary before the lookup:

```typescript
import { JsonSerializer } from '@cratis/fundamentals';

const json = JSON.stringify({
    accounts: {
        [JSON.stringify({ tenant: 'tenant-a' })]: { balance: 1200 }
    }
});
const projection = JsonSerializer.deserialize(Projection, json);

const key = new AccountKey();
key.tenant = 'tenant-a';

const summary = projection.accounts.get(key);
console.log(summary?.balance); // 1200

projection.accounts.set(key, { balance: 1200 });

for (const [accountKey, accountSummary] of projection.accounts.entries()) {
    console.log(accountKey.tenant, accountSummary.balance);
}
```

## Backend Interop

For backend serialization details, see [Complex Key Dictionaries](../../csharp/serialization/complex_key_dictionaries.md).
