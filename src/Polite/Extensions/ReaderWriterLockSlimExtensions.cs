using System.Diagnostics;

namespace Polite;

/// <summary>
/// Provides scope-based helpers that acquire a <see cref="ReaderWriterLockSlim"/> in a chosen mode and release it through <see cref="IDisposable"/>.
/// </summary>
/// <remarks>
/// Every helper returns a <see cref="ReaderWriterLockSlimToken"/> that holds the acquired lock until the token is disposed.
/// Declare the token with <c>using</c> so the matching exit method runs even if the protected work throws.
/// </remarks>
public static class ReaderWriterLockSlimExtensions
{
    /// <summary>Groups the lock acquisition helpers exposed for a <see cref="ReaderWriterLockSlim"/> receiver.</summary>
    /// <param name="readerWriterLockSlim">The lock that the generated helpers acquire.</param>
    extension(ReaderWriterLockSlim readerWriterLockSlim)
    {
        /// <summary>
        /// Acquires an exclusive write lock and returns a token that releases it on disposal.
        /// </summary>
        /// <returns>A token that exits write mode when disposed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the receiver is <see langword="null"/>.</exception>
        /// <remarks>Write mode excludes all other readers and writers, so use it only while mutating state guarded by the lock.</remarks>
        public ReaderWriterLockSlimToken UseWriteLock()
        {
            _ = readerWriterLockSlim ?? throw new ArgumentNullException(nameof(readerWriterLockSlim), "readerWriterLockSlim is null");

            return new ReaderWriterLockSlimToken(readerWriterLockSlim, LockType.Write);
        }

        /// <summary>
        /// Acquires a shared read lock and returns a token that releases it on disposal.
        /// </summary>
        /// <returns>A token that exits read mode when disposed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the receiver is <see langword="null"/>.</exception>
        /// <remarks>Multiple readers may hold the lock concurrently, while writers wait until every active read token has been disposed.</remarks>
        public ReaderWriterLockSlimToken UseReadLock()
        {
            _ = readerWriterLockSlim ?? throw new ArgumentNullException(nameof(readerWriterLockSlim), "readerWriterLockSlim is null");

            return new ReaderWriterLockSlimToken(readerWriterLockSlim, LockType.Read);
        }

        /// <summary>
        /// Acquires an upgradeable read lock and returns a token that releases it on disposal.
        /// </summary>
        /// <returns>A token that exits upgradeable-read mode when disposed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the receiver is <see langword="null"/>.</exception>
        /// <remarks>Only one thread can hold upgradeable-read mode at a time, and that thread may enter write mode without first releasing the read lock.</remarks>
        public ReaderWriterLockSlimToken UseUpgradeableReadLock()
        {
            _ = readerWriterLockSlim ?? throw new ArgumentNullException(nameof(readerWriterLockSlim), "readerWriterLockSlim is null");

            return new ReaderWriterLockSlimToken(readerWriterLockSlim, LockType.UpgradeableRead);
        }

    }


    /// <summary>
    /// Captures an acquired <see cref="ReaderWriterLockSlim"/> mode and releases that exact mode when disposed.
    /// </summary>
    /// <remarks>
    /// The token must be disposed exactly once by the thread that acquired the lock. Prefer a <c>using</c> statement or
    /// declaration to guarantee release on every exit path.
    /// </remarks>
    public readonly struct ReaderWriterLockSlimToken : IDisposable
    {

        /// <summary>The lock instance whose recorded mode is exited when the token is disposed.</summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private readonly ReaderWriterLockSlim readerWriterLockSlim;


        /// <summary>Gets the mode that was entered for this token and will be exited on disposal.</summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        public readonly LockType LockType;

        /// <summary>
        /// Initializes a token and enters the requested lock mode.
        /// </summary>
        /// <param name="readerWriterLockSlim">The lock to enter.</param>
        /// <param name="lockType">The mode to enter.</param>
        /// <exception cref="InvalidOperationException">Thrown when <paramref name="lockType"/> is not a defined <see cref="LockType"/> value.</exception>
        /// <remarks>This constructor blocks until the requested lock can be acquired and should normally be reached through one of the scoped helper methods.</remarks>
        internal ReaderWriterLockSlimToken(ReaderWriterLockSlim readerWriterLockSlim, LockType lockType)
        {
            LockType = lockType;

            this.readerWriterLockSlim = readerWriterLockSlim;

            if (lockType == LockType.Write)
            {
                this.readerWriterLockSlim.EnterWriteLock();
            }
            else if (lockType == LockType.Read)
            {
                this.readerWriterLockSlim.EnterReadLock();
            }
            else if (lockType == LockType.UpgradeableRead)
            {
                this.readerWriterLockSlim.EnterUpgradeableReadLock();
            }
            else
            {
                throw new InvalidOperationException($"invalid lock type : {lockType}");
            }

        }

        /// <summary>
        /// Exits the lock mode captured by this token.
        /// </summary>
        /// <remarks>
        /// The matching exit method is selected from <see cref="LockType"/>: <see cref="ReaderWriterLockSlim.ExitWriteLock"/>,
        /// <see cref="ReaderWriterLockSlim.ExitReadLock"/>, or <see cref="ReaderWriterLockSlim.ExitUpgradeableReadLock"/>.
        /// Disposing the token more than once is not supported.
        /// </remarks>
        void IDisposable.Dispose()
        {
            if (LockType == LockType.Write)
            {
                readerWriterLockSlim.ExitWriteLock();
            }
            else if (LockType == LockType.Read)
            {
                readerWriterLockSlim.ExitReadLock();
            }
            else if (LockType == LockType.UpgradeableRead)
            {
                readerWriterLockSlim.ExitUpgradeableReadLock();
            }
        }
    }


    /// <summary>
    /// Identifies the <see cref="ReaderWriterLockSlim"/> mode entered by a <see cref="ReaderWriterLockSlimToken"/>.
    /// </summary>
    public enum LockType
    {
        /// <summary>
        /// Exclusive write mode; no other thread can hold a read or write lock at the same time.
        /// </summary>
        Write,

        /// <summary>
        /// Shared read mode; multiple readers may proceed concurrently while writers are blocked.
        /// </summary>
        Read,

        /// <summary>
        /// Upgradeable read mode; only one thread may hold it, and it can later be upgraded to write mode.
        /// </summary>
        UpgradeableRead
    }

}