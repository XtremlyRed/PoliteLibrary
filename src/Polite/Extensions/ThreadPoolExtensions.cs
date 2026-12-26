using Polite;

namespace System.Threading;

/// <summary>
/// Provides strongly typed, generic overloads for scheduling synchronous and asynchronous work on the .NET thread pool.
/// </summary>
/// <remarks>
/// <para>Every overload queues work through <see cref="ThreadPool.QueueUserWorkItem(WaitCallback, object)"/>, passing the delegate and its arguments as a single state object so the caller's execution context flows to the callback.</para>
/// <para>Synchronous overloads are fire-and-forget: execution order and timing are not guaranteed, and exceptions thrown by the callback are not returned to the caller and may terminate the process.</para>
/// <para>Asynchronous overloads return a <see cref="TaskCompletionSource"/> whose task completes when the callback's awaitable finishes or faults with any exception the callback throws, including cancellation exceptions. The returned source is writable, so callers should observe it rather than complete it.</para>
/// </remarks>
public static class ThreadPoolExtensions
{
    /// <summary>
    /// Queues a parameterless delegate for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
    public static void QueueUserWorkItem(Action invoker)
    {
        _ = invoker ?? throw new ArgumentNullException(nameof(invoker));

        ThreadPool.QueueUserWorkItem(o => ((Action)o!)!(), invoker);
    }

    /// <summary>
    /// Queues a delegate that accepts one argument for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T">The type of the argument passed to the delegate.</typeparam>
    /// <param name="targetValue">The argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a parameterless asynchronous delegate on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts one argument on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T">The type of the argument passed to the delegate.</typeparam>
    /// <param name="targetValue">The argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a delegate that accepts two arguments for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a delegate that accepts three arguments for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a delegate that accepts four arguments for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a delegate that accepts five arguments for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a delegate that accepts six arguments for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue6">The sixth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a delegate that accepts seven arguments for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument passed to the delegate.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue6">The sixth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue7">The seventh argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues a delegate that accepts eight arguments for fire-and-forget execution on the thread pool.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument passed to the delegate.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument passed to the delegate.</typeparam>
    /// <typeparam name="T8">The type of the eighth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue6">The sixth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue7">The seventh argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue8">The eighth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate to invoke on a thread pool thread.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts two arguments on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts three arguments on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts four arguments on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts five arguments on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts six arguments on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue6">The sixth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts seven arguments on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument passed to the delegate.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue6">The sixth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue7">The seventh argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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

    /// <summary>
    /// Queues an asynchronous delegate that accepts eight arguments on the thread pool and returns a completion source that tracks it.
    /// </summary>
    /// <typeparam name="T1">The type of the first argument passed to the delegate.</typeparam>
    /// <typeparam name="T2">The type of the second argument passed to the delegate.</typeparam>
    /// <typeparam name="T3">The type of the third argument passed to the delegate.</typeparam>
    /// <typeparam name="T4">The type of the fourth argument passed to the delegate.</typeparam>
    /// <typeparam name="T5">The type of the fifth argument passed to the delegate.</typeparam>
    /// <typeparam name="T6">The type of the sixth argument passed to the delegate.</typeparam>
    /// <typeparam name="T7">The type of the seventh argument passed to the delegate.</typeparam>
    /// <typeparam name="T8">The type of the eighth argument passed to the delegate.</typeparam>
    /// <param name="targetValue1">The first argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue2">The second argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue3">The third argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue4">The fourth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue5">The fifth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue6">The sixth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue7">The seventh argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="targetValue8">The eighth argument supplied to <paramref name="invoker"/> when it runs.</param>
    /// <param name="invoker">The delegate that produces the awaitable operation to run.</param>
    /// <returns>A completion source whose task completes successfully when the awaitable finishes, or faults with any exception thrown by the delegate or the awaitable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="invoker"/> is <see langword="null"/>.</exception>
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
