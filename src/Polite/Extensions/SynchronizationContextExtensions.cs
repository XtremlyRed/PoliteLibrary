using Polite;

namespace System.Threading;

/// <summary>
/// Provides extension methods for posting synchronous actions and awaitable asynchronous operations to a <see cref="SynchronizationContext"/>.
/// </summary>
/// <remarks>
/// <para>
/// Each method forwards work to <see cref="SynchronizationContext.Post(SendOrPostCallback, object?)"/>; the target context controls threading, ordering, and whether the callback runs inline.
/// </para>
/// <para>
/// <c>Post</c> overloads do not wait for completion and propagate only exceptions thrown while scheduling. <c>PostAsync</c> overloads return a <see cref="TaskCompletionSource"/> whose task completes when the posted delegate finishes: successful completion sets the result, and any thrown exception is stored as the task exception, including <see cref="OperationCanceledException"/>.
/// </para>
/// <para>
/// If the target context discards posted callbacks, the returned task never completes. Avoid blocking a thread that the target context needs to process callbacks.
/// </para>
/// </remarks>
public static class SynchronizationContextExtensions
{
    extension(SynchronizationContext synchronizationContext)
    {
        /// <summary>
        /// Queues an action on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post(Action action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");
            synchronizationContext.Post(static action => ((Action)action!)(), action);
        }

        /// <summary>
        /// Queues an asynchronous delegate on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync(Func<TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();

            ValueTuple<Func<TaskEx>, TaskCompletionSource> valueTuple = ValueTuple.Create(funcTask, taskCompletionSource);

            synchronizationContext.Post(
                static async valueTuple =>
                {
                    (Func<TaskEx> funcTask, TaskCompletionSource completion) = (ValueTuple<Func<TaskEx>, TaskCompletionSource>)valueTuple!;

                    try
                    {
                        await funcTask().ConfigureAwait(false);
                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                valueTuple
            );

            return taskCompletionSource;
        }

        /// <summary>
        /// Queues an action that accepts one argument on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <typeparam name="TParameter">The type of the argument passed to the action.</typeparam>
        /// <param name="parameter">The argument passed to the action.</param>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post<TParameter>(TParameter parameter, Action<TParameter> action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");

            ValueTuple<Action<TParameter>, TParameter> valueTuple = ValueTuple.Create(action, parameter);

            synchronizationContext.Post(
                static valueTuple =>
                {
                    (Action<TParameter> action, TParameter parameter) = (ValueTuple<Action<TParameter>, TParameter>)valueTuple!;

                    action(parameter);
                },
                valueTuple
            );
        }

        /// <summary>
        /// Queues an asynchronous delegate that accepts one argument on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <typeparam name="TParameter">The type of the argument passed to the delegate.</typeparam>
        /// <param name="parameter">The argument passed to the delegate.</param>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync<TParameter>(TParameter parameter, Func<TParameter, TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();

            ValueTuple<Func<TParameter, TaskEx>, TParameter, TaskCompletionSource> valueTuple = ValueTuple.Create(funcTask, parameter, taskCompletionSource);

            synchronizationContext.Post(
                static async valueTuple =>
                {
                    (Func<TParameter, TaskEx> funcTask, TParameter parameter, TaskCompletionSource completion) = (ValueTuple<Func<TParameter, TaskEx>, TParameter, TaskCompletionSource>)valueTuple!;

                    try
                    {
                        await funcTask(parameter).ConfigureAwait(false);

                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                valueTuple
            );

            return taskCompletionSource;
        }

        /// <summary>
        /// Queues an action that accepts two arguments on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the action.</param>
        /// <param name="parameter2">The second argument passed to the action.</param>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post<T1, T2>(T1 parameter1, T2 parameter2, Action<T1, T2> action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");

            synchronizationContext.Post(
                static state =>
                {
                    (Action<T1, T2>? callback, T1? p1, T2? p2) = ((Action<T1, T2>, T1, T2))state!;
                    callback(p1, p2);
                },
                (action, parameter1, parameter2)
            );
        }

        /// <summary>
        /// Queues an asynchronous delegate that accepts two arguments on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the delegate.</param>
        /// <param name="parameter2">The second argument passed to the delegate.</param>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync<T1, T2>(T1 parameter1, T2 parameter2, Func<T1, T2, TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();
            synchronizationContext.Post(
                static async state =>
                {
                    (Func<T1, T2, TaskEx>? callback, T1? p1, T2? p2, TaskCompletionSource? completion) = ((Func<T1, T2, TaskEx>, T1, T2, TaskCompletionSource))state!;
                    try
                    {
                        await callback(p1, p2).ConfigureAwait(false);
                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                (funcTask, parameter1, parameter2, taskCompletionSource)
            );
            return taskCompletionSource;
        }

        /// <summary>
        /// Queues an action that accepts three arguments on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the action.</param>
        /// <param name="parameter2">The second argument passed to the action.</param>
        /// <param name="parameter3">The third argument passed to the action.</param>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post<T1, T2, T3>(T1 parameter1, T2 parameter2, T3 parameter3, Action<T1, T2, T3> action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");

            synchronizationContext.Post(
                static state =>
                {
                    (Action<T1, T2, T3>? callback, T1? p1, T2? p2, T3? p3) = ((Action<T1, T2, T3>, T1, T2, T3))state!;
                    callback(p1, p2, p3);
                },
                (action, parameter1, parameter2, parameter3)
            );
        }

        /// <summary>
        /// Queues an asynchronous delegate that accepts three arguments on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the delegate.</param>
        /// <param name="parameter2">The second argument passed to the delegate.</param>
        /// <param name="parameter3">The third argument passed to the delegate.</param>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync<T1, T2, T3>(T1 parameter1, T2 parameter2, T3 parameter3, Func<T1, T2, T3, TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();
            synchronizationContext.Post(
                static async state =>
                {
                    (Func<T1, T2, T3, TaskEx>? callback, T1? p1, T2? p2, T3? p3, TaskCompletionSource? completion) = ((Func<T1, T2, T3, TaskEx>, T1, T2, T3, TaskCompletionSource))state!;
                    try
                    {
                        await callback(p1, p2, p3).ConfigureAwait(false);
                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                (funcTask, parameter1, parameter2, parameter3, taskCompletionSource)
            );
            return taskCompletionSource;
        }

        /// <summary>
        /// Queues an action that accepts four arguments on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the action.</param>
        /// <param name="parameter2">The second argument passed to the action.</param>
        /// <param name="parameter3">The third argument passed to the action.</param>
        /// <param name="parameter4">The fourth argument passed to the action.</param>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post<T1, T2, T3, T4>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, Action<T1, T2, T3, T4> action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");

            synchronizationContext.Post(
                static state =>
                {
                    (Action<T1, T2, T3, T4>? callback, T1? p1, T2? p2, T3? p3, T4? p4) = ((Action<T1, T2, T3, T4>, T1, T2, T3, T4))state!;
                    callback(p1, p2, p3, p4);
                },
                (action, parameter1, parameter2, parameter3, parameter4)
            );
        }

        /// <summary>
        /// Queues an asynchronous delegate that accepts four arguments on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the delegate.</param>
        /// <param name="parameter2">The second argument passed to the delegate.</param>
        /// <param name="parameter3">The third argument passed to the delegate.</param>
        /// <param name="parameter4">The fourth argument passed to the delegate.</param>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync<T1, T2, T3, T4>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, Func<T1, T2, T3, T4, TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();
            synchronizationContext.Post(
                static async state =>
                {
                    (Func<T1, T2, T3, T4, TaskEx>? callback, T1? p1, T2? p2, T3? p3, T4? p4, TaskCompletionSource? completion) = ((Func<T1, T2, T3, T4, TaskEx>, T1, T2, T3, T4, TaskCompletionSource))state!;
                    try
                    {
                        await callback(p1, p2, p3, p4).ConfigureAwait(false);
                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                (funcTask, parameter1, parameter2, parameter3, parameter4, taskCompletionSource)
            );
            return taskCompletionSource;
        }

        /// <summary>
        /// Queues an action that accepts five arguments on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the action.</param>
        /// <param name="parameter2">The second argument passed to the action.</param>
        /// <param name="parameter3">The third argument passed to the action.</param>
        /// <param name="parameter4">The fourth argument passed to the action.</param>
        /// <param name="parameter5">The fifth argument passed to the action.</param>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post<T1, T2, T3, T4, T5>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, T5 parameter5, Action<T1, T2, T3, T4, T5> action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");

            synchronizationContext.Post(
                static state =>
                {
                    (Action<T1, T2, T3, T4, T5>? callback, T1? p1, T2? p2, T3? p3, T4? p4, T5? p5) = ((Action<T1, T2, T3, T4, T5>, T1, T2, T3, T4, T5))state!;
                    callback(p1, p2, p3, p4, p5);
                },
                (action, parameter1, parameter2, parameter3, parameter4, parameter5)
            );
        }

        /// <summary>
        /// Queues an asynchronous delegate that accepts five arguments on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the delegate.</param>
        /// <param name="parameter2">The second argument passed to the delegate.</param>
        /// <param name="parameter3">The third argument passed to the delegate.</param>
        /// <param name="parameter4">The fourth argument passed to the delegate.</param>
        /// <param name="parameter5">The fifth argument passed to the delegate.</param>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync<T1, T2, T3, T4, T5>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, T5 parameter5, Func<T1, T2, T3, T4, T5, TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();
            synchronizationContext.Post(
                static async state =>
                {
                    (Func<T1, T2, T3, T4, T5, TaskEx>? callback, T1? p1, T2? p2, T3? p3, T4? p4, T5? p5, TaskCompletionSource? completion) = ((Func<T1, T2, T3, T4, T5, TaskEx>, T1, T2, T3, T4, T5, TaskCompletionSource))state!;
                    try
                    {
                        await callback(p1, p2, p3, p4, p5).ConfigureAwait(false);
                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                (funcTask, parameter1, parameter2, parameter3, parameter4, parameter5, taskCompletionSource)
            );
            return taskCompletionSource;
        }

        /// <summary>
        /// Queues an action that accepts six arguments on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <typeparam name="T6">The type of the sixth argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the action.</param>
        /// <param name="parameter2">The second argument passed to the action.</param>
        /// <param name="parameter3">The third argument passed to the action.</param>
        /// <param name="parameter4">The fourth argument passed to the action.</param>
        /// <param name="parameter5">The fifth argument passed to the action.</param>
        /// <param name="parameter6">The sixth argument passed to the action.</param>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post<T1, T2, T3, T4, T5, T6>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, T5 parameter5, T6 parameter6, Action<T1, T2, T3, T4, T5, T6> action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");

            synchronizationContext.Post(
                static state =>
                {
                    (Action<T1, T2, T3, T4, T5, T6>? callback, T1? p1, T2? p2, T3? p3, T4? p4, T5? p5, T6? p6) = ((Action<T1, T2, T3, T4, T5, T6>, T1, T2, T3, T4, T5, T6))state!;
                    callback(p1, p2, p3, p4, p5, p6);
                },
                (action, parameter1, parameter2, parameter3, parameter4, parameter5, parameter6)
            );
        }

        /// <summary>
        /// Queues an asynchronous delegate that accepts six arguments on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <typeparam name="T6">The type of the sixth argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the delegate.</param>
        /// <param name="parameter2">The second argument passed to the delegate.</param>
        /// <param name="parameter3">The third argument passed to the delegate.</param>
        /// <param name="parameter4">The fourth argument passed to the delegate.</param>
        /// <param name="parameter5">The fifth argument passed to the delegate.</param>
        /// <param name="parameter6">The sixth argument passed to the delegate.</param>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync<T1, T2, T3, T4, T5, T6>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, T5 parameter5, T6 parameter6, Func<T1, T2, T3, T4, T5, T6, TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();
            synchronizationContext.Post(
                static async state =>
                {
                    (Func<T1, T2, T3, T4, T5, T6, TaskEx>? callback, T1? p1, T2? p2, T3? p3, T4? p4, T5? p5, T6? p6, TaskCompletionSource? completion) = ((Func<T1, T2, T3, T4, T5, T6, TaskEx>, T1, T2, T3, T4, T5, T6, TaskCompletionSource))state!;
                    try
                    {
                        await callback(p1, p2, p3, p4, p5, p6).ConfigureAwait(false);
                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                (funcTask, parameter1, parameter2, parameter3, parameter4, parameter5, parameter6, taskCompletionSource)
            );
            return taskCompletionSource;
        }

        /// <summary>
        /// Queues an action that accepts seven arguments on the synchronization context without waiting for the action to run.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <typeparam name="T6">The type of the sixth argument.</typeparam>
        /// <typeparam name="T7">The type of the seventh argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the action.</param>
        /// <param name="parameter2">The second argument passed to the action.</param>
        /// <param name="parameter3">The third argument passed to the action.</param>
        /// <param name="parameter4">The fourth argument passed to the action.</param>
        /// <param name="parameter5">The fifth argument passed to the action.</param>
        /// <param name="parameter6">The sixth argument passed to the action.</param>
        /// <param name="parameter7">The seventh argument passed to the action.</param>
        /// <param name="action">The action to invoke through the context.</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
        public void Post<T1, T2, T3, T4, T5, T6, T7>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, T5 parameter5, T6 parameter6, T7 parameter7, Action<T1, T2, T3, T4, T5, T6, T7> action)
        {
            _ = action ?? throw new ArgumentNullException(nameof(action), $"{nameof(action)} is null");

            synchronizationContext.Post(
                static state =>
                {
                    (Action<T1, T2, T3, T4, T5, T6, T7>? callback, T1? p1, T2? p2, T3? p3, T4? p4, T5? p5, T6? p6, T7? p7) = ((Action<T1, T2, T3, T4, T5, T6, T7>, T1, T2, T3, T4, T5, T6, T7))state!;
                    callback(p1, p2, p3, p4, p5, p6, p7);
                },
                (action, parameter1, parameter2, parameter3, parameter4, parameter5, parameter6, parameter7)
            );
        }

        /// <summary>
        /// Queues an asynchronous delegate that accepts seven arguments on the synchronization context and exposes its completion through a task source.
        /// </summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <typeparam name="T6">The type of the sixth argument.</typeparam>
        /// <typeparam name="T7">The type of the seventh argument.</typeparam>
        /// <param name="parameter1">The first argument passed to the delegate.</param>
        /// <param name="parameter2">The second argument passed to the delegate.</param>
        /// <param name="parameter3">The third argument passed to the delegate.</param>
        /// <param name="parameter4">The fourth argument passed to the delegate.</param>
        /// <param name="parameter5">The fifth argument passed to the delegate.</param>
        /// <param name="parameter6">The sixth argument passed to the delegate.</param>
        /// <param name="parameter7">The seventh argument passed to the delegate.</param>
        /// <param name="funcTask">The delegate to invoke through the context, returning an operation to await.</param>
        /// <returns>A <see cref="TaskCompletionSource"/> completed when the delegate's operation succeeds or faults; its task is faulted with any thrown exception.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="funcTask"/> is <see langword="null"/>.</exception>
        public TaskCompletionSource PostAsync<T1, T2, T3, T4, T5, T6, T7>(T1 parameter1, T2 parameter2, T3 parameter3, T4 parameter4, T5 parameter5, T6 parameter6, T7 parameter7, Func<T1, T2, T3, T4, T5, T6, T7, TaskEx> funcTask)
        {
            _ = funcTask ?? throw new ArgumentNullException(nameof(funcTask), $"{nameof(funcTask)} is null");

            TaskCompletionSource taskCompletionSource = new();
            synchronizationContext.Post(
                static async state =>
                {
                    (Func<T1, T2, T3, T4, T5, T6, T7, TaskEx>? callback, T1? p1, T2? p2, T3? p3, T4? p4, T5? p5, T6? p6, T7? p7, TaskCompletionSource? completion) = ((Func<T1, T2, T3, T4, T5, T6, T7, TaskEx>, T1, T2, T3, T4, T5, T6, T7, TaskCompletionSource))state!;
                    try
                    {
                        await callback(p1, p2, p3, p4, p5, p6, p7).ConfigureAwait(false);
                        completion.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                },
                (funcTask, parameter1, parameter2, parameter3, parameter4, parameter5, parameter6, parameter7, taskCompletionSource)
            );
            return taskCompletionSource;
        }
    }
}
