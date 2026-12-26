using System.ComponentModel;
using System.Diagnostics;

namespace Polite;

/// <summary>
/// Holds the statically registered shared object pool for a reference type <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The reference type managed by the pool.</typeparam>
/// <remarks>
/// <para>Each closed generic type gets its own independent registration slot. Register a pool during application startup with <see cref="Register(IPooledObjectPolicy{T})"/> or <see cref="Register{Target}()"/> before reading <see cref="Shared"/>.</para>
/// <para>Reading <see cref="Shared"/> before registration throws <see cref="InvalidOperationException"/>.</para>
/// </remarks>
public static class SimpleObjectPool<T>
    where T : class
{
    /// <summary>
    /// Runs before any static member access so the registration field starts as <see langword="null"/> deterministically.
    /// </summary>
    static SimpleObjectPool() { }

    /// <summary>
    /// Backing field holding the registered shared pool for this closed generic type.
    /// </summary>
    /// <remarks>The field is separate from <see cref="Shared"/> so <see cref="Register{Target}()"/> can test for an existing registration without triggering the getter's exception.</remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static AbstractObjectPool<T>? shared;

    /// <summary>
    /// Gets the pool registered for <typeparamref name="T"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when no pool has been registered for <typeparamref name="T"/>.</exception>
    public static AbstractObjectPool<T> Shared
    {
        get => shared ?? throw new InvalidOperationException($"The {typeof(T).FullName} shared pool has not been registered.");
        private set => shared = value;
    }

    /// <summary>
    /// Registers the shared pool for <typeparamref name="T"/> using a custom object policy.
    /// </summary>
    /// <param name="pooledObjectPolicy">The policy that creates, resets, and limits pooled objects.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="pooledObjectPolicy"/> is <see langword="null"/>.</exception>
    /// <remarks>The supplied policy is wrapped in the default pool implementation and replaces any pool that was previously registered.</remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register(IPooledObjectPolicy<T> pooledObjectPolicy)
    {
        _ = pooledObjectPolicy ?? throw new ArgumentNullException(nameof(pooledObjectPolicy), "The pooled object policy cannot be null.");

        Shared = new DefaultSimpleObjectPool(pooledObjectPolicy);
    }

    /// <summary>
    /// Registers the shared pool for <typeparamref name="T"/> using the default policy that creates <typeparamref name="Target"/> instances.
    /// </summary>
    /// <typeparam name="Target">The concrete type created by the policy; it must be a reference type assignable to <typeparamref name="T"/> with a public parameterless constructor.</typeparam>
    /// <remarks>
    /// <para>This overload is idempotent: when a pool is already registered for <typeparamref name="T"/>, the call returns without changing it.</para>
    /// <para>Registration checks the backing field directly so the throwing <see cref="Shared"/> getter is not invoked before the first registration.</para>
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
    /// Default <see cref="AbstractObjectPool{T}"/> implementation that delegates object creation, resetting, and capacity limits to an <see cref="IPooledObjectPolicy{T}"/>.
    /// </summary>
    /// <param name="pooledObjectPolicy">The policy used by this pool.</param>
    private class DefaultSimpleObjectPool(IPooledObjectPolicy<T> pooledObjectPolicy) : AbstractObjectPool<T>
    {
        /// <summary>
        /// The policy that creates instances, resets returned objects, and supplies the retained capacity limit.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        private readonly IPooledObjectPolicy<T> pooledObjectPolicy = pooledObjectPolicy;

        /// <summary>
        /// Resets an object with the policy and retains it only when the policy's reset succeeds.
        /// </summary>
        /// <param name="item">The object being returned to the pool.</param>
        public override void Return(T item)
        {
            if (pooledObjectPolicy.Reset(item))
            {
                base.Return(item);
            }
        }

        /// <summary>
        /// Gets the maximum number of objects this pool retains, as reported by the policy.
        /// </summary>
        protected override int MaximumRetained => pooledObjectPolicy.MaximumRetained;

        /// <summary>
        /// Creates a new object by delegating to the policy.
        /// </summary>
        /// <returns>The instance produced by <see cref="IPooledObjectPolicy{T}.Create"/>.</returns>
        protected override T CreateNew()
        {
            return pooledObjectPolicy.Create();
        }
    }

    /// <summary>
    /// Default policy that constructs <typeparamref name="Target"/> instances with its parameterless constructor and resets objects that implement <see cref="IResettable"/>.
    /// </summary>
    /// <typeparam name="Target">The concrete type created by this policy.</typeparam>
    internal sealed class DefaultPooledObjectPolicy<Target> : IPooledObjectPolicy<T>
        where Target : class, T, new()
    {
        /// <summary>
        /// Gets or sets the maximum number of objects the pool may retain; defaults to four times <see cref="Environment.ProcessorCount"/>.
        /// </summary>
        public int MaximumRetained { get; set; } = Environment.ProcessorCount * 4;

        /// <summary>
        /// Creates a new <typeparamref name="Target"/> instance with its public parameterless constructor.
        /// </summary>
        /// <returns>A new <typeparamref name="Target"/> instance.</returns>
        public T Create()
        {
            return new Target();
        }

        /// <summary>
        /// Resets an object if it implements <see cref="IResettable"/> and reports whether it may be pooled.
        /// </summary>
        /// <param name="obj">The object being returned to the pool.</param>
        /// <returns><see langword="true"/> when <paramref name="obj"/> is non-null and may be retained; <see langword="false"/> when <paramref name="obj"/> is <see langword="null"/>.</returns>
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
/// Defines the creation, reset, and retention policy used by an object pool.
/// </summary>
/// <typeparam name="T">The type of objects governed by the policy.</typeparam>
public interface IPooledObjectPolicy<T>
{
    /// <summary>
    /// Gets or sets the maximum number of objects the pool may keep for reuse.
    /// </summary>
    int MaximumRetained { set; get; }

    /// <summary>
    /// Creates a fresh object when the pool has no retained instance available.
    /// </summary>
    /// <returns>A new instance to hand to the caller.</returns>
    T Create();

    /// <summary>
    /// Prepares an object for reuse and decides whether it should be retained.
    /// </summary>
    /// <param name="obj">The object being returned to the pool.</param>
    /// <returns><see langword="true"/> when the object is ready to be pooled; <see langword="false"/> when it must be discarded.</returns>
    bool Reset(T obj);
}

/// <summary>
/// Defines a reset hook invoked by a pooled object policy before an object is retained for reuse.
/// </summary>
/// <remarks>Implement this interface on pooled types that must clear references or restore state between rents.</remarks>
public interface IResettable
{
    /// <summary>
    /// Clears or restores the object's state so it can be safely rented again.
    /// </summary>
    void Reset();
}

/// <summary>
/// Provides the shared thread-safe LIFO storage and lifecycle behavior for object pools.
/// </summary>
/// <typeparam name="T">The type of objects managed by the pool.</typeparam>
/// <remarks>Returned objects are stored in a LIFO stack protected by <see cref="SpinWaitLocker"/>, while object creation runs outside the lock so slow constructors do not block other threads.</remarks>
public abstract class AbstractObjectPool<T>
{
    /// <summary>
    /// Tracks how many objects are currently stored in <c>stack</c> so the capacity check is cheap.
    /// </summary>
    /// <remarks>Updated with interlocked operations while the spin lock is held.</remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int retainedCount;

    /// <summary>
    /// LIFO stack holding returned objects that are available for reuse.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Stack<T> stack = new();

    /// <summary>
    /// Mutable spin lock guarding <c>stack</c> and <c>retainedCount</c>.
    /// </summary>
    /// <remarks>The field must stay mutable because <see cref="SpinWaitLocker"/> is a mutable value type.</remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private SpinWaitLocker spinWaitLocker = new();

    /// <summary>
    /// Rents an object from the pool, reusing the most recently returned instance when one is available and otherwise creating a new one.
    /// </summary>
    /// <returns>A retained object removed from the pool, or the instance returned by <see cref="CreateNew"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the pool is empty and <see cref="CreateNew"/> returns <see langword="null"/>.</exception>
    public virtual T Rent()
    {
        T item = default!;

        bool found = false;

        try
        {
            spinWaitLocker.Lock();

            if (stack.Count > 0)
            {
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
            item = CreateNew() ?? throw new InvalidOperationException("Failed to create a new instance.");
        }

        return item;
    }

    /// <summary>
    /// Stores an object in the pool when retained capacity remains; otherwise the object is silently discarded.
    /// </summary>
    /// <param name="item">The object to return to the pool.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is <see langword="null"/>.</exception>
    /// <remarks>The capacity check and push happen while holding the spin lock, so concurrent returns cannot exceed <see cref="MaximumRetained"/>.</remarks>
    public virtual void Return(T item)
    {
        _ = item ?? throw new ArgumentNullException(nameof(item));

        try
        {
            spinWaitLocker.Lock();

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
    /// <returns>A newly created object instance; returning <see langword="null"/> causes <see cref="Rent"/> to throw.</returns>
    protected abstract T CreateNew();

    /// <summary>
    /// Gets the maximum number of objects this pool retains for reuse.
    /// </summary>
    /// <remarks>The default is <see cref="Environment.ProcessorCount"/>; derived pools can override it.</remarks>
    protected virtual int MaximumRetained { get; } = Environment.ProcessorCount;
}
