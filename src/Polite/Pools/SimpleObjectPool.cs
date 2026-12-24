using System.ComponentModel;
using System.Diagnostics;

namespace Polite;

/// <summary>
/// Provides a statically registered shared object pool for instances of <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The reference type of objects managed by the pool.</typeparam>
/// <remarks>
/// Each closed generic type has its own independent registration slot. Call
/// <see cref="Register(IPooledObjectPolicy{T})"/> or <see cref="Register{Target}()"/> during startup
/// before accessing <see cref="Shared"/>.
/// </remarks>
public static class SimpleObjectPool<T>
    where T : class
{
    /// <summary>
    /// Explicit static constructor that keeps initialization timing deterministic.
    /// </summary>
    static SimpleObjectPool() { }

    /// <summary>
    /// Stores the shared pool registered for this closed generic type.
    /// Kept separate from <see cref="Shared"/> so registration can inspect the slot without
    /// triggering the getter's exception when no pool exists yet.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static AbstractObjectPool<T>? shared;

    /// <summary>
    /// Gets the shared pool registered for <typeparamref name="T"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no pool has been registered for <typeparamref name="T"/>.
    /// </exception>
    public static AbstractObjectPool<T> Shared
    {
        get => shared ?? throw new InvalidOperationException($"The {typeof(T).FullName} shared pool has not been registered.");
        private set => shared = value;
    }

    /// <summary>
    /// Registers a shared pool backed by the specified object policy.
    /// </summary>
    /// <param name="pooledObjectPolicy">
    /// The policy that creates, resets, and limits pooled objects.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="pooledObjectPolicy"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// Calling this method replaces any previously registered shared pool.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register(IPooledObjectPolicy<T> pooledObjectPolicy)
    {
        _ = pooledObjectPolicy ?? throw new ArgumentNullException(nameof(pooledObjectPolicy), "The pooled object policy cannot be null.");

        Shared = new DefaultSimpleObjectPool(pooledObjectPolicy);
    }

    /// <summary>
    /// Registers a shared pool for <typeparamref name="T"/> using
    /// <typeparamref name="Target"/> as the concrete type created by the default policy.
    /// </summary>
    /// <typeparam name="Target">
    /// The concrete type created by the default policy. It must derive from or implement
    /// <typeparamref name="T"/> and expose a public parameterless constructor.
    /// </typeparam>
    /// <remarks>
    /// This overload does nothing when a pool has already been registered for <typeparamref name="T"/>.
    /// It checks the <c>shared</c> field directly to avoid invoking the throwing <see cref="Shared"/>
    /// getter before the first registration.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register<Target>()
        where Target : class, T, new()
    {
        if (shared is null)
        {
            Shared = new DefaultSimpleObjectPool(new DefaultPooledObjectPolicy<Target>());
        }
    }

    /// <summary>
    /// Default pool implementation that delegates object creation, resetting, and capacity
    /// decisions to an <see cref="IPooledObjectPolicy{T}"/>.
    /// </summary>
    /// <param name="pooledObjectPolicy">The policy used by this pool.</param>
    private class DefaultSimpleObjectPool(IPooledObjectPolicy<T> pooledObjectPolicy) : AbstractObjectPool<T>
    {
        /// <summary>
        /// Policy used to create and reset objects and to determine the retained capacity.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private readonly IPooledObjectPolicy<T> pooledObjectPolicy = pooledObjectPolicy;

        /// <summary>
        /// Resets the object through the policy and returns it to the pool only when the policy
        /// accepts it.
        /// </summary>
        /// <param name="item">The object to return to the pool.</param>
        public override void Return(T item)
        {
            if (pooledObjectPolicy.Reset(item))
            {
                base.Return(item);
            }
        }

        /// <summary>
        /// Gets the maximum number of objects retained by this pool, as configured by the policy.
        /// </summary>
        protected override int MaximumRetained => pooledObjectPolicy.MaximumRetained;

        /// <summary>
        /// Creates a new object using the registered policy.
        /// </summary>
        /// <returns>A newly created object instance.</returns>
        protected override T CreateNew()
        {
            return pooledObjectPolicy.Create();
        }
    }

    /// <summary>
    /// Default policy that creates instances of <typeparamref name="Target"/> with
    /// <c>new Target()</c> and resets objects implementing <see cref="IResettable"/>.
    /// </summary>
    /// <typeparam name="Target">The concrete type created by this policy.</typeparam>
    internal sealed class DefaultPooledObjectPolicy<Target> : IPooledObjectPolicy<T>
        where Target : class, T, new()
    {
        /// <summary>
        /// Gets or sets the maximum number of objects retained by the pool.
        /// Defaults to four times the logical processor count.
        /// </summary>
        public int MaximumRetained { get; set; } = Environment.ProcessorCount * 4;

        /// <summary>
        /// Creates a new instance of <typeparamref name="Target"/>.
        /// </summary>
        /// <returns>A new <typeparamref name="Target"/> instance.</returns>
        public T Create()
        {
            return new Target();
        }

        /// <summary>
        /// Resets the specified object when it implements <see cref="IResettable"/>.
        /// </summary>
        /// <param name="obj">The object to reset.</param>
        /// <returns>
        /// <see langword="true"/> when the object is non-null and can be returned to the pool;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        public bool Reset(T obj)
        {
            if (obj is null)
            {
                return false;
            }

            if (obj is IResettable resettable)
            {
                resettable.Reset();
            }

            return true;
        }
    }
}

/// <summary>
/// Defines how an object pool creates, resets, and limits pooled objects.
/// </summary>
/// <typeparam name="T">The type of objects managed by the policy.</typeparam>
public interface IPooledObjectPolicy<T>
{
    /// <summary>
    /// Gets or sets the maximum number of objects the pool may retain.
    /// </summary>
    int MaximumRetained { set; get; }

    /// <summary>
    /// Creates a new object when the pool has no available instance.
    /// </summary>
    /// <returns>A new object instance.</returns>
    T Create();

    /// <summary>
    /// Resets an object before it is returned to the pool.
    /// </summary>
    /// <param name="obj">The object being returned.</param>
    /// <returns>
    /// <see langword="true"/> if the object may be retained; otherwise, <see langword="false"/>.
    /// </returns>
    bool Reset(T obj);
}

/// <summary>
/// Provides a reset hook for objects that can be reused by a pool.
/// </summary>
/// <remarks>
/// The default implementation performs no work, so implementers only need to override it when
/// cleanup is required.
/// </remarks>
public interface IResettable
{
    /// <summary>
    /// Clears or restores the object's state before reuse.
    /// </summary>
    void Reset() { }
}

/// <summary>
/// Provides the common thread-safe storage and lifecycle logic for object pools.
/// </summary>
/// <typeparam name="T">The type of objects managed by the pool.</typeparam>
/// <remarks>
/// The pool uses a LIFO stack guarded by <see cref="SpinWaitLocker"/>. Creation and policy callbacks
/// are performed outside the lock where possible to keep critical sections short.
/// </remarks>
public abstract class AbstractObjectPool<T>
{
    /// <summary>
    /// Number of objects currently retained in <c>stack</c>.
    /// Updated with interlocked operations while the spin lock is held.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int retainedCount;

    /// <summary>
    /// LIFO storage for returned objects.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Stack<T> stack = new();

    /// <summary>
    /// Lightweight spin-based lock protecting <c>stack</c> and <c>retainedCount</c>.
    /// Must remain a mutable field because the locker is a mutable struct.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private SpinWaitLocker spinWaitLocker = new();

    /// <summary>
    /// Rents an object from the pool, creating a new one when no retained object is available.
    /// </summary>
    /// <returns>A pooled or newly created object instance.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the pool cannot create a non-null instance.
    /// </exception>
    public virtual T Rent()
    {
        T item = default!;

        bool found = false;

        try
        {
            spinWaitLocker.Lock();

            if (stack.Count > 0)
            {
                // Fast path: reuse the most recently returned instance.
                item = stack.Pop();

                found = true;

                Interlocked.Decrement(ref retainedCount);
            }
        }
        finally
        {
            spinWaitLocker.Unlock();
        }

        if (found == false)
        {
            // Create outside the lock so creation logic does not block other threads.
            item = CreateNew() ?? throw new InvalidOperationException("Failed to create a new instance.");
        }

        return item;
    }

    /// <summary>
    /// Returns an object to the pool when the pool has capacity.
    /// </summary>
    /// <param name="item">The object to return.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="item"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// Objects returned after the pool reaches <see cref="MaximumRetained"/> are discarded.
    /// </remarks>
    public virtual void Return(T item)
    {
        _ = item ?? throw new ArgumentNullException(nameof(item));

        try
        {
            spinWaitLocker.Lock();

            // Check capacity while holding the lock so concurrent returns cannot exceed the limit.
            int currentCount = Volatile.Read(ref retainedCount);

            if (currentCount < MaximumRetained)
            {
                stack.Push(item);

                Interlocked.Increment(ref retainedCount);
            }
        }
        finally
        {
            spinWaitLocker.Unlock();
        }
    }

    /// <summary>
    /// Creates a new object when the pool has no retained instance available.
    /// </summary>
    /// <returns>A newly created object instance.</returns>
    protected abstract T CreateNew();

    /// <summary>
    /// Gets the maximum number of objects this pool may retain.
    /// </summary>
    /// <remarks>
    /// The default value is the logical processor count; derived pools can override it.
    /// </remarks>
    protected virtual int MaximumRetained { get; } = Environment.ProcessorCount;
}
