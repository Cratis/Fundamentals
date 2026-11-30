// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace Cratis.Reactive;

/// <summary>
/// Holds extension methods for <see cref="ISubject{T}"/>.
/// </summary>
public static class ObservableExtensions
{
    /// <summary>
    /// Completes the subject when the <see cref="CancellationToken"/> is cancelled.
    /// </summary>
    /// <typeparam name="TResult">Type of result.</typeparam>
    /// <param name="subject">The subject to complete.</param>
    /// <param name="cancellationToken">The cancellation token to observe.</param>
    /// <returns>The subject.</returns>
    public static ISubject<TResult> CompletedBy<TResult>(this ISubject<TResult> subject, CancellationToken cancellationToken)
    {
        cancellationToken.Register(subject.OnCompleted);
        return subject;
    }

    /// <summary>
    /// Invokes an action and wraps the observable result in a subject. The action's token is canceled on completion, error, or disposal.
    /// </summary>
    /// <param name="instance">The instance to extend.</param>
    /// <param name="action">The action to invoke that returns an observable.</param>
    /// <typeparam name="TResult">Type of result.</typeparam>
    /// <returns>A subject that also implements <see cref="IDisposable"/>.</returns>
    /// <remarks>
    /// The returned subject replays its most recent value to whoever subscribes to it. Callers wrap an observable
    /// here and hand the subject on to a consumer that subscribes later, so a source emitting synchronously while
    /// it is being subscribed - a <see cref="BehaviorSubject{T}"/> seed, a <see cref="ReplaySubject{T}"/> buffer,
    /// anything backed by in-memory state - would otherwise emit into a subject nobody is listening to yet and the
    /// value would be lost for good.
    /// </remarks>
#pragma warning disable RCS1175 // Unused 'this' parameter
#pragma warning disable IDE0060 // Remove unused parameter
    public static ISubject<TResult> InvokeAndWrapWithSubject<TResult>(this object instance, Func<CancellationToken, IObservable<TResult>> action)
#pragma warning restore IDE0060 // Remove unused parameter
#pragma warning restore RCS1175 // Unused 'this' parameter
        => WrapWithReplayingSubject(action, observable => observable);

    /// <summary>
    /// Invokes an action and wraps the observable result in a subject. The action's token is canceled on completion, error, or disposal.
    /// </summary>
    /// <param name="instance">The instance to extend.</param>
    /// <param name="action">The action to invoke that returns an observable.</param>
    /// <param name="transform">The transform to apply to the observable result.</param>
    /// <typeparam name="TResult">Type of result.</typeparam>
    /// <typeparam name="TSource">Type of source.</typeparam>
    /// <returns>A subject that also implements <see cref="IDisposable"/>.</returns>
    /// <remarks>
    /// The returned subject replays its most recent value - see <see cref="InvokeAndWrapWithSubject{TResult}"/> for why.
    /// </remarks>
#pragma warning disable RCS1175 // Unused 'this' parameter
#pragma warning disable IDE0060 // Remove unused parameter
    public static ISubject<TResult> InvokeAndWrapWithTransformSubject<TResult, TSource>(this object instance, Func<CancellationToken, IObservable<TSource>> action, Func<TSource, TResult> transform)
#pragma warning restore IDE0060 // Remove unused parameter
#pragma warning restore RCS1175 // Unused 'this' parameter
        => WrapWithReplayingSubject(action, observable => observable.Select(transform));

    static ReplayingObservableSubject<TResult> WrapWithReplayingSubject<TResult, TSource>(
        Func<CancellationToken, IObservable<TSource>> action,
        Func<IObservable<TSource>, IObservable<TResult>> compose) =>
        ReplayingObservableSubject<TResult>.Create(token => compose(action(token)));
}
