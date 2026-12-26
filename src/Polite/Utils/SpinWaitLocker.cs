using System.Diagnostics;

namespace Polite;

/// <summary>
/// Provides a lightweight, non-reentrant mutual-exclusion lock that busy-waits using <see cref="SpinWait"/>.
/// </summary>
/// <remarks>
/// Use this type only for very short synchronous critical sections; spinning under contention consumes CPU and provides
/// no fairness guarantee. Because this is a mutable value type, copying it produces an independent lock. Keep it in a
/// mutable field and never access it through a readonly field, property, or other expression that copies the value. Both
/// the default value and the parameterless constructor create an unlocked instance. The lock does not track ownership,
/// so every successful <see cref="Lock"/> must be paired with exactly one <see cref="Unlock"/>, preferably in a
/// <see langword="finally"/> block. Never lock recursively or hold the lock across an <see langword="await"/>.
/// </remarks>
public struct SpinWaitLocker
{
    /// <summary>
    /// Initializes a new unlocked instance.
    /// </summary>
    public SpinWaitLocker() { }

    /// <summary>
    /// Stores the lock state: <c>0</c> when unlocked and <c>1</c> when held.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int locker = 0;

    /// <summary>
    /// Spins until the lock becomes available and then acquires it.
    /// </summary>
    /// <remarks>
    /// The method performs an optimistic read before attempting an interlocked compare-exchange. It has no timeout or
    /// cancellation support and may wait indefinitely while another thread holds the lock.
    /// </remarks>
    public void Lock()
    {
        SpinWait spinWait = new();

        while (true)
        {
            if (Volatile.Read(ref locker) == 0 && Interlocked.CompareExchange(ref locker, 1, 0) == 0)
            {
                return;
            }

            spinWait.SpinOnce();
        }
    }

    /// <summary>
    /// Releases the lock and publishes prior writes to the next thread that acquires it.
    /// </summary>
    /// <remarks>
    /// The caller must currently hold the lock and must not call this method more than once for a single acquisition.
    /// </remarks>
    public void Unlock()
    {
        Volatile.Write(ref locker, 0);
    }
}
