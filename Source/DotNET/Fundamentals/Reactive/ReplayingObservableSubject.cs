// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reactive.Disposables;
using System.Reactive.Subjects;

namespace Cratis.Reactive;

/// <summary>Owns the replay buffer and resources of an eagerly wrapped observable.</summary>
/// <typeparam name="T">The result type.</typeparam>
internal sealed class ReplayingObservableSubject<T> : ISubject<T>, IDisposable
{
    readonly Lock _gate = new();
    readonly ReplaySubject<T> _replay = new(1);
    readonly SingleAssignmentDisposable _cleanup = new();
    int _operations;
    bool _terminated;
    bool _disposed;

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<T> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_gate)
        {
            ThrowIfDisposed();
            _operations++;
        }
        try { return _replay.Subscribe(observer); }
        finally { Exit(); }
    }

    /// <inheritdoc/>
    public void OnNext(T value) => Publish(value, false);

    /// <inheritdoc/>
    public void OnCompleted() => Terminate(null, false);

    /// <inheritdoc/>
    public void OnError(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        Terminate(error, false);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        bool cleanUp;
        bool releaseReplay;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            cleanUp = !_terminated;
            releaseReplay = _operations == 0;
        }
        try { if (releaseReplay) _replay.Dispose(); }
        finally { if (cleanUp) _cleanup.Dispose(); }
    }

    /// <summary>Starts the observable before making the owning subject available to its caller.</summary>
    /// <param name="factory">Creates the source observable with the owned cancellation token.</param>
    /// <returns>The owning subject.</returns>
    /// <exception cref="AggregateException">Starting the source and cleaning up both fail.</exception>
    internal static ReplayingObservableSubject<T> Create(Func<CancellationToken, IObservable<T>> factory)
    {
        var subject = new ReplayingObservableSubject<T>();
        try
        {
            subject.Connect(factory);
            return subject;
        }
        catch (Exception startupError)
        {
            try { subject.Dispose(); }
            catch (Exception cleanupError) { throw new AggregateException(startupError, cleanupError); }
            throw;
        }
    }

    static void Release(IDisposable upstream, CancellationTokenSource cancellation)
    {
        try { upstream.Dispose(); }
        finally
        {
            try { cancellation.Cancel(); }
            finally { cancellation.Dispose(); }
        }
    }

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The cleanup disposable owns the token source and always disposes it in Release.")]
    void Connect(Func<CancellationToken, IObservable<T>> factory)
    {
        var cancellation = new CancellationTokenSource();
        var upstream = Disposable.Empty;
        try
        {
            upstream = factory(cancellation.Token).Subscribe(
                value => Publish(value, true),
                error => Terminate(error, true),
                () => Terminate(null, true));
        }
        finally
        {
            // Synchronous termination requests cleanup first. Do not run it until Subscribe can hand back its handle.
            _cleanup.Disposable = Disposable.Create(() => Release(upstream, cancellation));
        }
    }

    void Publish(T value, bool fromSource)
    {
        if (!TryEnter(fromSource, false)) return;
        try { _replay.OnNext(value); }
        finally { Exit(); }
    }

    void Terminate(Exception? error, bool fromSource)
    {
        if (!TryEnter(fromSource, true)) return;
        try
        {
            if (error is null) _replay.OnCompleted();
            else _replay.OnError(error);
        }
        finally { Exit(); }
    }

    bool TryEnter(bool fromSource, bool terminal)
    {
        lock (_gate)
        {
            if (!fromSource) ThrowIfDisposed();
            if (_disposed || _terminated) return false;
            _terminated = terminal;
            _operations++;
            return true;
        }
    }

    void Exit()
    {
        bool releaseReplay;
        bool cleanUp;
        lock (_gate)
        {
            if (--_operations != 0) return;
            releaseReplay = _disposed;

            // Replay can queue a terminal notification behind a reentrant value callback.
            cleanUp = _terminated;
        }
        try { if (releaseReplay) _replay.Dispose(); }
        finally { if (cleanUp) _cleanup.Dispose(); }
    }

    [SuppressMessage("Usage", "CA1513:Use ObjectDisposedException throw helper", Justification = "Preserve ReplaySubject's exception without an object name.")]
    void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(string.Empty);
    }
}
