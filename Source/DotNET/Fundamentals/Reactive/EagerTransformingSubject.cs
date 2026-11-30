// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reactive.Disposables;
using System.Reactive.Subjects;

namespace Cratis.Reactive;

/// <summary>Owns the two subscriptions of the eager, compatibility lifetime.</summary>
/// <typeparam name="TSource">Source value type.</typeparam>
/// <typeparam name="TResult">Result value type.</typeparam>
internal sealed class EagerTransformingSubject<TSource, TResult> : ISubject<TResult>, IDisposable
{
    readonly ISubject<TSource> _source;
    readonly ReplaySubject<TResult> _result = new(1);
    readonly SingleAssignmentDisposable _transformation = new();
    readonly SingleAssignmentDisposable _completion = new();
    readonly Lock _gate = new();
    int _operations;
    bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="EagerTransformingSubject{TSource, TResult}"/> class.</summary>
    /// <param name="source">Caller-owned source facade.</param>
    /// <param name="transform">Transformation.</param>
    internal EagerTransformingSubject(ISubject<TSource> source, Func<TSource, TResult> transform)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(transform, "selector");
        _source = source;
        _transformation.Disposable = source.Subscribe(
            value => ForwardValue(value, transform),
            ForwardTerminal,
            () => ForwardTerminal(null));
        _completion.Disposable = source.Subscribe(_ => { }, _ => { }, Dispose);
    }

    /// <inheritdoc/>
    public void OnNext(TResult value)
    {
        lock (_gate) ThrowIfDisposed();
        _result.OnNext(value);
    }

    /// <inheritdoc/>
    public void OnError(Exception error) => _source.OnError(error);

    /// <inheritdoc/>
    public void OnCompleted() => _source.OnCompleted();

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<TResult> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_gate) ThrowIfDisposed();
        return _result.Subscribe(observer);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;

            // Keep replay alive until both the detach and any already admitted forwards finish.
            _operations++;
        }
        try { _transformation.Dispose(); }
        finally
        {
            try { _completion.Dispose(); }
            finally { Exit(); }
        }
    }

    bool TryEnter()
    {
        lock (_gate)
        {
            if (_disposed || _transformation.IsDisposed) return false;
            _operations++;
            return true;
        }
    }

    void Exit()
    {
        bool release;
        lock (_gate) release = --_operations == 0 && _disposed;
        if (release) _result.Dispose();
    }

    void ForwardValue(TSource value, Func<TSource, TResult> transform)
    {
        if (!TryEnter()) return;
        try
        {
            TResult result;
            try { result = transform(value); }
            catch (Exception error)
            {
                EndForwarding(error);
                return;
            }
            _result.OnNext(result);
        }
        catch
        {
            _transformation.Dispose();
            throw;
        }
        finally { Exit(); }
    }

    void ForwardTerminal(Exception? error)
    {
        if (!TryEnter()) return;
        try { EndForwarding(error); }
        finally { Exit(); }
    }

    void EndForwarding(Exception? error)
    {
        try
        {
            if (error is null) _result.OnCompleted();
            else _result.OnError(error);
        }
        finally { _transformation.Dispose(); }
    }

    [SuppressMessage("Usage", "CA1513:Use ObjectDisposedException throw helper", Justification = "Preserve ReplaySubject's exception without an object name.")]
    void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(string.Empty);
    }
}
