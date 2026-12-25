using Polite;

namespace System.Threading;

/// <summary>Provides strongly typed helpers for scheduling work on the thread pool.</summary>
/// <remarks>
/// <para>Work is queued through <see cref="ThreadPool.QueueUserWorkItem(WaitCallback, object)"/>, which flows the caller's execution context. Execution order and timing are not guaranteed.</para>
/// <para>Synchronous callbacks are fire-and-forget; their exceptions are not returned to the caller. An unhandled callback exception may terminate the process.</para>
/// <para>For asynchronous callbacks, await the returned completion source's <c>Task</c>. Callback exceptions, including cancellation exceptions, fault that task. The source is writable; callers should not complete it themselves.</para>
/// </remarks>
public static class ThreadPoolExtensions
{
    /// <summary>Queues a parameterless action for execution on the thread pool.</summary>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem(Action invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(o => ((Action)o!)!(), invoker);
    }

    /// <summary>Queues an action with one argument for execution on the thread pool.</summary>
    /// <typeparam name="T">The type of the argument.</typeparam>
    /// <param name="targetValue">The argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T>(T targetValue, Action<T> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T targetValue, Action<T> callback) = (ValueTuple<T, Action<T>>)o!;

                callback(targetValue);
            },
            ValueTuple.Create(targetValue, invoker)
        );
    }

    /// <summary>Queues a parameterless asynchronous delegate for execution on the thread pool.</summary>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync(Func<TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<TaskEx> funcTask, TaskCompletionSource taskCompletion) = (ValueTuple<Func<TaskEx>, TaskCompletionSource>)o!;

                try
                {
                    await funcTask().ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            ValueTuple.Create(invoker, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an asynchronous delegate with one argument for execution on the thread pool.</summary>
    /// <typeparam name="T">The type of the argument.</typeparam>
    /// <param name="targetValue">The argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T>(T targetValue, Func<T, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T, TaskEx> funcTask, T targetValue, TaskCompletionSource taskCompletion) = (ValueTuple<Func<T, TaskEx>, T, TaskCompletionSource>)o!;

                try
                {
                    await funcTask(targetValue).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            ValueTuple.Create(invoker, targetValue, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an action with two arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the action.</param>
    /// <param name="targetValue2">The second argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T1, T2>(T1 targetValue1, T2 targetValue2, Action<T1, T2> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T1 targetValue1, T2 targetValue2, Action<T1, T2> callback) = (ValueTuple<T1, T2, Action<T1, T2>>)o!;

                callback(targetValue1, targetValue2);
            },
            ValueTuple.Create(targetValue1, targetValue2, invoker)
        );
    }

    /// <summary>Queues an action with three arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the action.</param>
    /// <param name="targetValue2">The second argument passed to the action.</param>
    /// <param name="targetValue3">The third argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T1, T2, T3>(T1 targetValue1, T2 targetValue2, T3 targetValue3, Action<T1, T2, T3> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T1 targetValue1, T2 targetValue2, T3 targetValue3, Action<T1, T2, T3> callback) = (ValueTuple<T1, T2, T3, Action<T1, T2, T3>>)o!;

                callback(targetValue1, targetValue2, targetValue3);
            },
            ValueTuple.Create(targetValue1, targetValue2, targetValue3, invoker)
        );
    }

    /// <summary>Queues an action with four arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the action.</param>
    /// <param name="targetValue2">The second argument passed to the action.</param>
    /// <param name="targetValue3">The third argument passed to the action.</param>
    /// <param name="targetValue4">The fourth argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T1, T2, T3, T4>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, Action<T1, T2, T3, T4> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, Action<T1, T2, T3, T4> callback) = (ValueTuple<T1, T2, T3, T4, Action<T1, T2, T3, T4>>)o!;

                callback(targetValue1, targetValue2, targetValue3, targetValue4);
            },
            ValueTuple.Create(targetValue1, targetValue2, targetValue3, targetValue4, invoker)
        );
    }

    /// <summary>Queues an action with five arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the action.</param>
    /// <param name="targetValue2">The second argument passed to the action.</param>
    /// <param name="targetValue3">The third argument passed to the action.</param>
    /// <param name="targetValue4">The fourth argument passed to the action.</param>
    /// <param name="targetValue5">The fifth argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T1, T2, T3, T4, T5>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, Action<T1, T2, T3, T4, T5> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, Action<T1, T2, T3, T4, T5> callback) = (ValueTuple<T1, T2, T3, T4, T5, Action<T1, T2, T3, T4, T5>>)o!;

                callback(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5);
            },
            ValueTuple.Create(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, invoker)
        );
    }

    /// <summary>Queues an action with six arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the action.</param>
    /// <param name="targetValue2">The second argument passed to the action.</param>
    /// <param name="targetValue3">The third argument passed to the action.</param>
    /// <param name="targetValue4">The fourth argument passed to the action.</param>
    /// <param name="targetValue5">The fifth argument passed to the action.</param>
    /// <param name="targetValue6">The sixth argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T1, T2, T3, T4, T5, T6>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, Action<T1, T2, T3, T4, T5, T6> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, Action<T1, T2, T3, T4, T5, T6> callback) = (ValueTuple<T1, T2, T3, T4, T5, T6, Action<T1, T2, T3, T4, T5, T6>>)o!;

                callback(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6);
            },
            ValueTuple.Create(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, invoker)
        );
    }

    /// <summary>Queues an action with seven arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the action.</param>
    /// <param name="targetValue2">The second argument passed to the action.</param>
    /// <param name="targetValue3">The third argument passed to the action.</param>
    /// <param name="targetValue4">The fourth argument passed to the action.</param>
    /// <param name="targetValue5">The fifth argument passed to the action.</param>
    /// <param name="targetValue6">The sixth argument passed to the action.</param>
    /// <param name="targetValue7">The seventh argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T1, T2, T3, T4, T5, T6, T7>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, Action<T1, T2, T3, T4, T5, T6, T7> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, Action<T1, T2, T3, T4, T5, T6, T7> callback) = ((T1, T2, T3, T4, T5, T6, T7, Action<T1, T2, T3, T4, T5, T6, T7>))o!;

                callback(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7);
            },
            (targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7, invoker)
        );
    }

    /// <summary>Queues an action with eight arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument.</typeparam>
    /// <typeparam name="T8">The type of the eighth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the action.</param>
    /// <param name="targetValue2">The second argument passed to the action.</param>
    /// <param name="targetValue3">The third argument passed to the action.</param>
    /// <param name="targetValue4">The fourth argument passed to the action.</param>
    /// <param name="targetValue5">The fifth argument passed to the action.</param>
    /// <param name="targetValue6">The sixth argument passed to the action.</param>
    /// <param name="targetValue7">The seventh argument passed to the action.</param>
    /// <param name="targetValue8">The eighth argument passed to the action.</param>
    /// <param name="invoker">The action to invoke.</param>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem<T1, T2, T3, T4, T5, T6, T7, T8>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, T8 targetValue8, Action<T1, T2, T3, T4, T5, T6, T7, T8> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(
            static o =>
            {
                (T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, T8 targetValue8, Action<T1, T2, T3, T4, T5, T6, T7, T8> callback) = ((T1, T2, T3, T4, T5, T6, T7, T8, Action<T1, T2, T3, T4, T5, T6, T7, T8>))o!;

                callback(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7, targetValue8);
            },
            (targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7, targetValue8, invoker)
        );
    }

    /// <summary>Queues an asynchronous delegate with two arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the delegate.</param>
    /// <param name="targetValue2">The second argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T1, T2>(T1 targetValue1, T2 targetValue2, Func<T1, T2, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T1, T2, TaskEx> funcTask, T1 targetValue1, T2 targetValue2, TaskCompletionSource taskCompletion) = (ValueTuple<Func<T1, T2, TaskEx>, T1, T2, TaskCompletionSource>)o!;

                try
                {
                    await funcTask(targetValue1, targetValue2).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            ValueTuple.Create(invoker, targetValue1, targetValue2, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an asynchronous delegate with three arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the delegate.</param>
    /// <param name="targetValue2">The second argument passed to the delegate.</param>
    /// <param name="targetValue3">The third argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T1, T2, T3>(T1 targetValue1, T2 targetValue2, T3 targetValue3, Func<T1, T2, T3, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T1, T2, T3, TaskEx> funcTask, T1 targetValue1, T2 targetValue2, T3 targetValue3, TaskCompletionSource taskCompletion) = (ValueTuple<Func<T1, T2, T3, TaskEx>, T1, T2, T3, TaskCompletionSource>)o!;

                try
                {
                    await funcTask(targetValue1, targetValue2, targetValue3).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            ValueTuple.Create(invoker, targetValue1, targetValue2, targetValue3, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an asynchronous delegate with four arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the delegate.</param>
    /// <param name="targetValue2">The second argument passed to the delegate.</param>
    /// <param name="targetValue3">The third argument passed to the delegate.</param>
    /// <param name="targetValue4">The fourth argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T1, T2, T3, T4>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, Func<T1, T2, T3, T4, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T1, T2, T3, T4, TaskEx> funcTask, T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, TaskCompletionSource taskCompletion) = (ValueTuple<Func<T1, T2, T3, T4, TaskEx>, T1, T2, T3, T4, TaskCompletionSource>)o!;

                try
                {
                    await funcTask(targetValue1, targetValue2, targetValue3, targetValue4).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            ValueTuple.Create(invoker, targetValue1, targetValue2, targetValue3, targetValue4, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an asynchronous delegate with five arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the delegate.</param>
    /// <param name="targetValue2">The second argument passed to the delegate.</param>
    /// <param name="targetValue3">The third argument passed to the delegate.</param>
    /// <param name="targetValue4">The fourth argument passed to the delegate.</param>
    /// <param name="targetValue5">The fifth argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T1, T2, T3, T4, T5>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, Func<T1, T2, T3, T4, T5, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T1, T2, T3, T4, T5, TaskEx> funcTask, T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, TaskCompletionSource taskCompletion) = (ValueTuple<Func<T1, T2, T3, T4, T5, TaskEx>, T1, T2, T3, T4, T5, TaskCompletionSource>)o!;

                try
                {
                    await funcTask(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            ValueTuple.Create(invoker, targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an asynchronous delegate with six arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the delegate.</param>
    /// <param name="targetValue2">The second argument passed to the delegate.</param>
    /// <param name="targetValue3">The third argument passed to the delegate.</param>
    /// <param name="targetValue4">The fourth argument passed to the delegate.</param>
    /// <param name="targetValue5">The fifth argument passed to the delegate.</param>
    /// <param name="targetValue6">The sixth argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T1, T2, T3, T4, T5, T6>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, Func<T1, T2, T3, T4, T5, T6, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T1, T2, T3, T4, T5, T6, TaskEx> funcTask, T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, TaskCompletionSource taskCompletion) = ((Func<T1, T2, T3, T4, T5, T6, TaskEx>, T1, T2, T3, T4, T5, T6, TaskCompletionSource))o!;

                try
                {
                    await funcTask(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            (invoker, targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an asynchronous delegate with seven arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the delegate.</param>
    /// <param name="targetValue2">The second argument passed to the delegate.</param>
    /// <param name="targetValue3">The third argument passed to the delegate.</param>
    /// <param name="targetValue4">The fourth argument passed to the delegate.</param>
    /// <param name="targetValue5">The fifth argument passed to the delegate.</param>
    /// <param name="targetValue6">The sixth argument passed to the delegate.</param>
    /// <param name="targetValue7">The seventh argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T1, T2, T3, T4, T5, T6, T7>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, Func<T1, T2, T3, T4, T5, T6, T7, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T1, T2, T3, T4, T5, T6, T7, TaskEx> funcTask, T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, TaskCompletionSource taskCompletion) = ((Func<T1, T2, T3, T4, T5, T6, T7, TaskEx>, T1, T2, T3, T4, T5, T6, T7, TaskCompletionSource))o!;

                try
                {
                    await funcTask(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            (invoker, targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7, taskCompletionSource)
        );

        return taskCompletionSource;
    }

    /// <summary>Queues an asynchronous delegate with eight arguments for execution on the thread pool.</summary>
    /// <typeparam name="T1">The type of the first argument.</typeparam>
    /// <typeparam name="T2">The type of the second argument.</typeparam>
    /// <typeparam name="T3">The type of the third argument.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument.</typeparam>
    /// <typeparam name="T8">The type of the eighth argument.</typeparam>
    /// <param name="targetValue1">The first argument passed to the delegate.</param>
    /// <param name="targetValue2">The second argument passed to the delegate.</param>
    /// <param name="targetValue3">The third argument passed to the delegate.</param>
    /// <param name="targetValue4">The fourth argument passed to the delegate.</param>
    /// <param name="targetValue5">The fifth argument passed to the delegate.</param>
    /// <param name="targetValue6">The sixth argument passed to the delegate.</param>
    /// <param name="targetValue7">The seventh argument passed to the delegate.</param>
    /// <param name="targetValue8">The eighth argument passed to the delegate.</param>
    /// <param name="invoker">The delegate returning the operation to await.</param>
    /// <returns>A completion source whose task completes after the delegate's operation finishes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static TaskCompletionSource QueueUserWorkItemAsync<T1, T2, T3, T4, T5, T6, T7, T8>(T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, T8 targetValue8, Func<T1, T2, T3, T4, T5, T6, T7, T8, TaskEx> invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        TaskCompletionSource taskCompletionSource = new();

        ThreadPool.QueueUserWorkItem(
            async o =>
            {
                (Func<T1, T2, T3, T4, T5, T6, T7, T8, TaskEx> funcTask, T1 targetValue1, T2 targetValue2, T3 targetValue3, T4 targetValue4, T5 targetValue5, T6 targetValue6, T7 targetValue7, T8 targetValue8, TaskCompletionSource taskCompletion) = ((Func<T1, T2, T3, T4, T5, T6, T7, T8, TaskEx>, T1, T2, T3, T4, T5, T6, T7, T8, TaskCompletionSource))o!;

                try
                {
                    await funcTask(targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7, targetValue8).ConfigureAwait(false);

                    taskCompletion.TrySetResult();
                }
                catch (Exception ex)
                {
                    taskCompletion.TrySetException(ex);
                }
            },
            (invoker, targetValue1, targetValue2, targetValue3, targetValue4, targetValue5, targetValue6, targetValue7, targetValue8, taskCompletionSource)
        );

        return taskCompletionSource;
    }
}
