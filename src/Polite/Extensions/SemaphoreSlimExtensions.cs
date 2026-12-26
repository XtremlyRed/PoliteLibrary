using System.Diagnostics;

namespace Polite;

/// <summary>
/// Provides exclusive-lock helpers for <see cref="SemaphoreSlim"/> through an <see cref="IDisposable"/> token that releases the semaphore when disposed.
/// </summary>
/// <example>
/// <code>
/// using (semaphore.UseExclusiveLock())
/// {
///     // protected work
/// }
/// </code>
/// </example>
internal static class SemaphoreSlimExtensions
{
    /// <summary>
    /// Waits synchronously until the semaphore can be entered and returns a token that releases it when disposed.
    /// </summary>
    /// <param name="semaphoreSlim">The semaphore to enter.</param>
    /// <returns>An <see cref="ExclusiveLock"/> token that releases the semaphore once when disposed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="semaphoreSlim"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when <paramref name="semaphoreSlim"/> has already been disposed.</exception>
    public static ExclusiveLock UseExclusiveLock(this SemaphoreSlim semaphoreSlim)
    {
        _ = semaphoreSlim ?? throw new ArgumentNullException(nameof(semaphoreSlim));

        semaphoreSlim.Wait();

        ExclusiveLock exclusiveLock = new(semaphoreSlim);

        return exclusiveLock;
    }

    /// <summary>
    /// Asynchronously waits until the semaphore can be entered and returns a token that releases it when disposed.
    /// </summary>
    /// <param name="semaphoreSlim">The semaphore to enter.</param>
    /// <returns>An awaitable token that releases the semaphore once when disposed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="semaphoreSlim"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when <paramref name="semaphoreSlim"/> has already been disposed.</exception>
    public static async TaskExIDisposable UseExclusiveLockAsync(this SemaphoreSlim semaphoreSlim)
    {
        _ = semaphoreSlim ?? throw new ArgumentNullException(nameof(semaphoreSlim));

        await semaphoreSlim.WaitAsync().ConfigureAwait(false);

        ExclusiveLock exclusiveLock = new(semaphoreSlim);

        return exclusiveLock;
    }

    /// <summary>
    /// Represents an acquired <see cref="SemaphoreSlim"/> and releases it when disposed.
    /// </summary>
    /// <param name="semaphore">The acquired semaphore to release when the token is disposed, or <see langword="null"/> for an empty token.</param>
    public struct ExclusiveLock(SemaphoreSlim? semaphore) : IDisposable
    {
        /// <summary>
        /// Holds the acquired semaphore until <see cref="IDisposable"/> disposal clears the reference to prevent a second release.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private SemaphoreSlim? semaphore = semaphore;

        /// <summary>
        /// Releases the acquired semaphore once by atomically clearing the stored reference before calling <c>Release()</c>.
        /// </summary>
        void IDisposable.Dispose()
        {
            if (Interlocked.Exchange(ref semaphore, null) is SemaphoreSlim slim)
            {
                slim.Release();
            }
        }
    }
}
