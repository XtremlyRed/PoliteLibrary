using System.Diagnostics;

namespace Polite;

/// <summary>
/// Synchronizes producers and consumers of a stream of items using an internal queue and a semaphore.
/// </summary>
/// <typeparam name="T">The type of items passed through the notifier.</typeparam>
/// <remarks>
/// Producers call <see cref="Notify(T)"/> to enqueue an item and signal a waiting consumer. Consumers await
/// <see cref="WaitAsync"/> to dequeue the next available item. Queue access is protected by a lightweight spin lock,
/// while waiting is coordinated asynchronously by a <see cref="SemaphoreSlim"/>.
/// </remarks>
public class SyncNotify<T>
{
    /// <summary>
    /// Coordinates asynchronous consumers with producers; its initial count is zero so consumers wait until an item is
    /// published.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly SemaphoreSlim semaphoreSlim = new(0);

    /// <summary>
    /// Stores published items until a consumer dequeues them in <see cref="WaitAsync"/>.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Queue<T> queue = new();

    /// <summary>
    /// Stores the spin-lock state used to guard <see cref="queue"/>: <c>0</c> when unlocked and <c>1</c> when held.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int locker;

    /// <summary>
    /// Asynchronously waits for and removes the next published item.
    /// </summary>
    /// <returns>
    /// A task that completes with the next available item once a producer calls <see cref="Notify(T)"/>.
    /// </returns>
    /// <remarks>
    /// The method awaits the semaphore and then dequeues under the spin lock. If a signal does not correspond to an
    /// available item, it loops and waits again.
    /// </remarks>
    public virtual async
#if NETSTANDARD2_0
    Task<T>
#else
    ValueTask<T>
#endif

    WaitAsync()
    {
        // Retry when a wake-up does not find an item in the queue.
        AGAIN:
        await semaphoreSlim.WaitAsync().ConfigureAwait(false);

        try
        {
            // Serialize access to the queue with the lightweight spin lock.
            SpinWait spinWait = default;

            while (Interlocked.CompareExchange(ref locker, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            if (queue.Count > 0)
            {
                return queue.Dequeue();
            }
        }
        finally
        {
            Interlocked.Exchange(ref locker, 0);
        }

        // No item was available after the signal, so wait for another notification.
        goto AGAIN;
    }

    /// <summary>
    /// Publishes an item and wakes one waiting consumer.
    /// </summary>
    /// <param name="item">The item to enqueue for consumption.</param>
    /// <remarks>
    /// The item is enqueued while holding the spin lock, and the semaphore is released after the lock is cleared so a
    /// waiting consumer can dequeue the item.
    /// </remarks>
    public virtual void Notify(T item)
    {
        try
        {
            // Serialize access to the queue with the lightweight spin lock.
            SpinWait spinWait = default;

            while (Interlocked.CompareExchange(ref locker, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            queue.Enqueue(item);
        }
        finally
        {
            Interlocked.Exchange(ref locker, 0);
        }

        // Wake one consumer now that the item is safely in the queue.
        semaphoreSlim.Release();
    }
}

#if !NETSTANDARD2_0

/// <summary>
/// Provides asynchronous enumeration helpers for <see cref="SyncNotify{T}"/>.
/// </summary>
/// <remarks>
/// These helpers depend on <see cref="IAsyncEnumerable{T}"/> and are therefore excluded from .NET Standard 2.0 builds.
/// </remarks>
public static class SyncNotifyExtensions
{
    /// <summary>
    /// Creates an infinite asynchronous sequence that yields each item published through
    /// <see cref="SyncNotify{T}.Notify(T)"/>.
    /// </summary>
    /// <typeparam name="T">The type of items yielded by the sequence.</typeparam>
    /// <param name="syncNotify">The notifier to consume items from.</param>
    /// <returns>An asynchronous sequence that yields items as they are notified.</returns>
    /// <remarks>
    /// The sequence never completes on its own; enumeration continues waiting for new notifications until the caller
    /// stops enumerating.
    /// </remarks>
    public static async IAsyncEnumerable<T> GenerateEnumerableAsync<T>(this SyncNotify<T> syncNotify)
    {
        while (true)
        {
            T value = await syncNotify.WaitAsync().ConfigureAwait(false);

            yield return value;
        }
    }
}

#endif
