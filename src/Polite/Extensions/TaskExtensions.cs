using System.Runtime.CompilerServices;

namespace System.Threading;

/// <summary>
/// Provides extension methods that expose configured awaiters for task completion sources, collections of tasks, and delay intervals, plus an exception-swallowing delay helper.
/// </summary>
public static class TaskExtensions
{
    /// <summary>
    /// Returns a configured awaiter for the task owned by a task completion source.
    /// </summary>
    /// <typeparam name="T">The result type produced by the task.</typeparam>
    /// <param name="taskCompletionSource">The source whose task will be awaited.</param>
    /// <returns>An awaiter configured with <c>ConfigureAwait(false)</c> so continuations do not resume on the captured synchronization context.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="taskCompletionSource"/> is <see langword="null"/>.</exception>
    public static ConfiguredTaskAwaitable<T>.ConfiguredTaskAwaiter GetAwaiter<T>(this TaskCompletionSource<T> taskCompletionSource)
    {
        _ = taskCompletionSource ?? throw new ArgumentNullException(nameof(taskCompletionSource));

        return taskCompletionSource.Task.ConfigureAwait(false).GetAwaiter();
    }

    /// <summary>
    /// Returns a configured awaiter that completes when every task in an array of task completion sources completes.
    /// </summary>
    /// <typeparam name="T">The result type produced by each task completion source.</typeparam>
    /// <param name="taskCompletionSources">The task completion sources whose tasks are combined with <see cref="Task.WhenAll(IEnumerable{Task})"/>.</param>
    /// <returns>An awaiter configured with <c>ConfigureAwait(false)</c> for the combined task, yielding the results in source order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="taskCompletionSources"/> is <see langword="null"/>.</exception>
    public static ConfiguredTaskAwaitable<T[]>.ConfiguredTaskAwaiter GetAwaiter<T>(this TaskCompletionSource<T>[] taskCompletionSources)
    {
        _ = taskCompletionSources ?? throw new ArgumentNullException(nameof(taskCompletionSources));

        return Task.WhenAll(taskCompletionSources.Select(i => i.Task)).ConfigureAwait(false).GetAwaiter();
    }

    /// <summary>
    /// Returns a configured awaiter that completes when every task in a sequence of task completion sources completes.
    /// </summary>
    /// <typeparam name="T">The result type produced by each task completion source.</typeparam>
    /// <param name="taskCompletionSources">The task completion sources whose tasks are combined with <see cref="Task.WhenAll(IEnumerable{Task})"/>.</param>
    /// <returns>An awaiter configured with <c>ConfigureAwait(false)</c> for the combined task, yielding the results in enumeration order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="taskCompletionSources"/> is <see langword="null"/>.</exception>
    public static ConfiguredTaskAwaitable<T[]>.ConfiguredTaskAwaiter GetAwaiter<T>(this IEnumerable<TaskCompletionSource<T>> taskCompletionSources)
    {
        _ = taskCompletionSources ?? throw new ArgumentNullException(nameof(taskCompletionSources));

        return Task.WhenAll(taskCompletionSources.Select(i => i.Task)).ConfigureAwait(false).GetAwaiter();
    }

    /// <summary>
    /// Creates a configured awaiter for a delay of the specified duration so a <see cref="TimeSpan"/> can be awaited directly.
    /// </summary>
    /// <param name="tasks">The duration to delay.</param>
    /// <returns>An awaiter configured with <c>ConfigureAwait(false)</c> for <see cref="Task.Delay(TimeSpan)"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="tasks"/> represents a delay less than -1 millisecond.</exception>
    public static ConfiguredTaskAwaitable.ConfiguredTaskAwaiter GetAwaiter(this TimeSpan tasks)
    {
        return Task.Delay(tasks).ConfigureAwait(false).GetAwaiter();
    }

    /// <summary>
    /// Returns a configured awaiter that completes when every task in a sequence completes.
    /// </summary>
    /// <param name="tasks">The tasks combined with <see cref="Task.WhenAll(IEnumerable{Task})"/>.</param>
    /// <returns>An awaiter configured with <c>ConfigureAwait(false)</c> for the combined task.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tasks"/> is <see langword="null"/>.</exception>
    public static ConfiguredTaskAwaitable.ConfiguredTaskAwaiter GetAwaiter(this IEnumerable<Task> tasks)
    {
        _ = tasks ?? throw new ArgumentNullException(nameof(tasks));

        return Task.WhenAll(tasks).ConfigureAwait(false).GetAwaiter();
    }

    /// <summary>
    /// Returns a configured awaiter that completes when every result-bearing task in a sequence completes and yields all results in order.
    /// </summary>
    /// <typeparam name="T">The result type produced by each task.</typeparam>
    /// <param name="tasks">The tasks combined with <see cref="Task.WhenAll(IEnumerable{Task})"/>.</param>
    /// <returns>An awaiter configured with <c>ConfigureAwait(false)</c> for the combined task.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tasks"/> is <see langword="null"/>.</exception>
    public static ConfiguredTaskAwaitable<T[]>.ConfiguredTaskAwaiter GetAwaiter<T>(this IEnumerable<Task<T>> tasks)
    {
        _ = tasks ?? throw new ArgumentNullException(nameof(tasks));

        return Task.WhenAll(tasks).ConfigureAwait(false).GetAwaiter();
    }

    /// <summary>
    /// Waits for a delay interval without propagating cancellation or delay failures.
    /// </summary>
    /// <remarks>
    /// Any exception thrown by <see cref="Task.Delay(TimeSpan, CancellationToken)"/> or raised while awaiting it, including <see cref="OperationCanceledException"/> and <see cref="ArgumentOutOfRangeException"/>, is caught and reported as <see langword="false"/>.
    /// </remarks>
    /// <param name="timeSpan">The duration to delay.</param>
    /// <param name="token">The token that cancels the delay.</param>
    /// <returns>A task that yields <see langword="true"/> when the delay completes; otherwise <see langword="false"/> when it is canceled or fails.</returns>
    public static async TaskExBoolean SafeDelayAsync(TimeSpan timeSpan, CancellationToken token = default!)
    {
        try
        {
            await Task.Delay(timeSpan, token).ConfigureAwait(false);

            return true;
        }
        catch
        {
            return false;
        }
    }
}
