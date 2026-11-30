// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Cratis.Concepts;

/// <summary>
/// Retains completed calculations within a weight budget and shares in-flight work by key.
/// </summary>
/// <typeparam name="TKey">The complete input identity of a calculation.</typeparam>
/// <typeparam name="TValue">The calculated value, with the constructor metadata required by Lazy.</typeparam>
/// <param name="weight">Measures a completed value, or null for unit weight.</param>
/// <param name="weightBudget">The aggregate retained weight limit.</param>
/// <param name="entryWeightLimit">The maximum weight of one retained value.</param>
internal sealed class GenerationCache<TKey, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TValue>(
    Func<TValue, int>? weight = null,
    int weightBudget = 128,
    int entryWeightLimit = 1)
    where TKey : notnull
{
    const int Capacity = 128;
    readonly ConcurrentDictionary<TKey, TValue> _entries = new();
    readonly Dictionary<TKey, Lazy<TValue>> _inFlight = [];
    readonly Queue<(TKey Key, int Weight)> _retentionOrder = new();
    readonly Lock _missLock = new();
    int _retainedWeight;

    /// <summary>
    /// Gets a retained value or shares its construction with concurrent callers.
    /// </summary>
    /// <param name="key">The input identity.</param>
    /// <param name="create">The calculation used for a missing key.</param>
    /// <returns>The completed value; failed calculations are not retained.</returns>
    internal TValue Get(TKey key, Func<TKey, TValue> create)
    {
        if (_entries.TryGetValue(key, out var cached))
        {
            return cached;
        }

        Lazy<TValue> pending;
        lock (_missLock)
        {
            if (_entries.TryGetValue(key, out cached))
            {
                return cached;
            }

            if (!_inFlight.TryGetValue(key, out var shared))
            {
                shared = new(() => Build(key, create), LazyThreadSafetyMode.ExecutionAndPublication);
                _inFlight.Add(key, shared);
            }

            pending = shared;
        }

        return pending.Value;
    }

    TValue Build(TKey key, Func<TKey, TValue> create)
    {
        try
        {
            var value = create(key);
            var entryWeight = weight?.Invoke(value) ?? 1;
            if (entryWeight <= entryWeightLimit && entryWeight <= weightBudget)
            {
                lock (_missLock)
                {
                    Retain(key, value, entryWeight);
                }
            }

            return value;
        }
        finally
        {
            lock (_missLock)
            {
                _inFlight.Remove(key);
            }
        }
    }

    void Retain(TKey key, TValue value, int entryWeight)
    {
        while (_retentionOrder.Count == Capacity || entryWeight > weightBudget - _retainedWeight)
        {
            var evicted = _retentionOrder.Dequeue();
            _entries.TryRemove(evicted.Key, out _);
            _retainedWeight -= evicted.Weight;
        }

        _entries[key] = value;
        _retentionOrder.Enqueue((key, entryWeight));
        _retainedWeight += entryWeight;
    }
}
