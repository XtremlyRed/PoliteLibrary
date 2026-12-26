using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Polite;

/// <summary>
/// Provides a lightweight, power-of-two bucketed pool of arrays of <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The element type of the pooled arrays.</typeparam>
/// <remarks>
/// <para>Rented lengths are rounded up to the next power of two, with a minimum length of two. Arrays whose length is at most <c>2 * 1024</c> are first cached in a per-thread slot, one array per bucket index, to avoid cross-thread contention; every other array is stored in a shared bucket that holds up to 256 arrays per size.</para>
/// <para>Shared buckets are protected by a minimal spin lock built from <see cref="Interlocked"/> and <see cref="SpinWait"/>. Returned arrays must have a power-of-two length; other lengths, including zero, are rejected by <see cref="Return"/>.</para>
/// <para>Use the process-wide <see cref="Shared"/> instance for convenience, or derive a pool to override <see cref="Create"/> when arrays need custom allocation or initialization.</para>
/// </remarks>
public abstract class SimpleArrayPool<T>
{
    /// <summary>
    /// Concrete default pool used by <see cref="Shared"/>; it inherits the base bucket layout and array creation behavior unchanged.
    /// </summary>
    private class SimpleArrayPoolImpl : SimpleArrayPool<T> { }

    /// <summary>
    /// Gets the process-wide pool instance for arrays of <typeparamref name="T"/>.
    /// </summary>
    /// <remarks>This field is initialized once per closed generic type and is safe to use from any thread.</remarks>
    public static readonly SimpleArrayPool<T> Shared = new SimpleArrayPoolImpl();

    /// <summary>
    /// Largest array length that is eligible for the per-thread cache, equal to 2048 elements.
    /// </summary>
    /// <remarks>Arrays up to this length are tried in the current thread's slot before the shared bucket is used.</remarks>
    private const int ThreadLocalMaxSize = 2 * 1024;

    /// <summary>
    /// Maximum number of arrays that a single shared bucket can retain.
    /// </summary>
    private const int MaxBucketCount = 256;

    /// <summary>
    /// Shared buckets indexed by the base-2 logarithm of the array length.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Bucket[] buckets;

    /// <summary>
    /// Per-thread cache of small arrays, created lazily for each thread that rents or returns them.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly ThreadLocal<ThreadLocalCache> threadCache;

    /// <summary>
    /// Initializes the shared buckets and the lazy per-thread cache storage.
    /// </summary>
    /// <remarks>The pool allocates 32 buckets, one for each possible power-of-two length index from 0 through 31; only indexes actually requested are populated with arrays.</remarks>
    protected SimpleArrayPool()
    {
        buckets = new Bucket[32];

        for (int i = 0; i < 32; i++)
        {
            buckets[i] = new Bucket(MaxBucketCount);
        }

        threadCache = new ThreadLocal<ThreadLocalCache>(() => new ThreadLocalCache(), trackAllValues: false);
    }

    /// <summary>
    /// Rents an array whose length is the next power of two greater than or equal to the requested length.
    /// </summary>
    /// <remarks>
    /// The search first checks the current thread's cache when the rounded length is at most 2048 elements, then the shared bucket for that size, and finally allocates a new array through <see cref="Create"/>.
    /// </remarks>
    /// <param name="length">The minimum number of elements required; must be non-negative.</param>
    /// <returns>An array with a power-of-two length greater than or equal to <paramref name="length"/>, with a minimum length of two.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="length"/> is negative.</exception>
    public T[] Rent(int length)
    {
        if (length < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length));
        }

        uint arrayLength = NextPowerOfTwo(length);

        int indexkey = BitIndex(arrayLength);

        if ((int)arrayLength <= ThreadLocalMaxSize)
        {
            if (threadCache.Value!.TryPop(indexkey, out T[]? array))
            {
                return array;
            }
        }

        Bucket bucket = buckets[indexkey];

        return bucket.TryPop(out T[]? values) ? values : Create((int)arrayLength);
    }

    /// <summary>
    /// Returns an array to the pool for later reuse when its length is a positive power of two.
    /// </summary>
    /// <remarks>
    /// Arrays of at most 2048 elements are offered to the current thread's cache first; if that slot already holds an array, the shared bucket for the same size is used instead. Arrays are stored without clearing their contents.
    /// </remarks>
    /// <param name="array">The array to return to the pool.</param>
    /// <returns><see langword="true"/> when the array was accepted by the thread cache or a shared bucket; <see langword="false"/> when <paramref name="array"/> is <see langword="null"/>, its length is not a positive power of two, or the shared bucket is full.</returns>
    public bool Return(T[] array)
    {
        if (array == null || IsPowerOfTwo(array.Length) == false)
        {
            return false;
        }

        int indexkey = BitIndex((uint)array.Length);

        if (array.Length <= ThreadLocalMaxSize)
        {
            if (threadCache.Value!.TryPush(indexkey, array))
            {
                return true;
            }
        }

        Bucket bucket = buckets[indexkey];

        return bucket.TryPush(array);
    }

    /// <summary>
    /// Allocates a new array of the requested power-of-two length.
    /// </summary>
    /// <remarks>Override this method in a derived pool to customize allocation or initialize array contents.</remarks>
    /// <param name="targetLength">The power-of-two length of the array to create.</param>
    /// <returns>A newly allocated array with <paramref name="targetLength"/> elements.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected virtual T[] Create(int targetLength)
    {
        return new T[targetLength];
    }

    /// <summary>
    /// Stores returned arrays of one power-of-two length in a fixed-size, LIFO slot array.
    /// </summary>
    /// <remarks>Access to the slot array and count is serialized with a minimal spin lock implemented using <see cref="Interlocked"/> and <see cref="SpinWait"/>.</remarks>
    /// <param name="maxCapacity">The maximum number of arrays this bucket can hold.</param>
    private class Bucket(int maxCapacity)
    {
        /// <summary>
        /// Number of arrays currently stored in <c>items</c>; also the index of the next free slot.
        /// </summary>
        private int count = 0;
        /// <summary>
        /// Spin lock state: zero when unlocked and one when a thread holds the bucket.
        /// </summary>
        private int locker;
        /// <summary>
        /// Fixed-size storage for returned arrays; only entries below <c>count</c> are occupied.
        /// </summary>
        private readonly T[][] items = new T[maxCapacity][];

        /// <summary>
        /// Attempts to append an array to the bucket under the spin lock.
        /// </summary>
        /// <param name="item">The array to store.</param>
        /// <returns><see langword="true"/> when the array was stored; <see langword="false"/> when the bucket already contains its maximum capacity of arrays.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryPush(T[] item)
        {
            bool pushResult = false;

            SpinWait spinWait = default;

            while (Interlocked.CompareExchange(ref locker, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            if (count < maxCapacity)
            {
                items[count++] = item;

                pushResult = true;
            }

            Interlocked.Exchange(ref locker, 0);

            return pushResult;
        }

        /// <summary>
        /// Attempts to remove the most recently stored array from the bucket under the spin lock.
        /// </summary>
        /// <param name="value">Receives the removed array when the method returns <see langword="true"/>; otherwise <see langword="null"/>.</param>
        /// <returns><see langword="true"/> when an array was removed; <see langword="false"/> when the bucket is empty.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryPop(out T[] value)
        {
            value = null!;

            SpinWait spinWait = default;

            while (Interlocked.CompareExchange(ref locker, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            if (count > 0)
            {
                int idx = --count;

                value = items[idx];

                items[idx] = null!;
            }

            Interlocked.Exchange(ref locker, 0);

            return value is not null;
        }
    }

    /// <summary>
    /// Per-thread cache that holds at most one small array per bucket index to avoid contention on shared buckets.
    /// </summary>
    private class ThreadLocalCache
    {
        /// <summary>
        /// One cache slot per bucket index; each slot holds either a single array or <see langword="null"/>.
        /// </summary>
        public readonly T[][] slots = new T[32][];

        /// <summary>
        /// Attempts to store an array in the thread-local slot for a bucket index.
        /// </summary>
        /// <param name="indexkey">The bucket index identifying the slot.</param>
        /// <param name="array">The array to store.</param>
        /// <returns><see langword="true"/> when the slot was empty and the array was stored; <see langword="false"/> when the slot already holds an array.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryPush(int indexkey, T[] array)
        {
            if (slots[indexkey] == null)
            {
                slots[indexkey] = array;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Attempts to remove and clear the array in the thread-local slot for a bucket index.
        /// </summary>
        /// <param name="indexkey">The bucket index identifying the slot.</param>
        /// <param name="array">Receives the removed array, or <see langword="null"/> when the slot is empty.</param>
        /// <returns><see langword="true"/> when an array was removed; <see langword="false"/> when the slot is empty.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryPop(int indexkey, out T[] array)
        {
            array = slots[indexkey];

            if (array != null)
            {
                slots[indexkey] = null!;

                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Rounds a requested length up to the smallest power of two that is greater than or equal to it.
    /// </summary>
    /// <remarks>The result is clamped to a minimum of two, so requests for zero or one element also yield a length of two.</remarks>
    /// <param name="value">The requested minimum array length.</param>
    /// <returns>The rounded power-of-two length as an unsigned integer, always at least two.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint NextPowerOfTwo(int value)
    {
        uint x = (uint)Math.Max(value, 2);
        x--;
        x |= x >> 1;
        x |= x >> 2;
        x |= x >> 4;
        x |= x >> 8;
        x |= x >> 16;
        x++;
        return x;
    }

    /// <summary>
    /// Computes the base-2 logarithm of a power-of-two value, which is the index of its bucket.
    /// </summary>
    /// <param name="value">A power-of-two length to map to a bucket index.</param>
    /// <returns>The number of right shifts needed to reduce <paramref name="value"/> to zero.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int BitIndex(uint value)
    {
        int index = 0;

        while ((value >>= 1) != 0)
        {
            index++;
        }

        return index;
    }

    /// <summary>
    /// Tests whether an integer is a positive power of two.
    /// </summary>
    /// <param name="x">The integer to test.</param>
    /// <returns><see langword="true"/> when <paramref name="x"/> is greater than zero and has exactly one bit set; otherwise <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsPowerOfTwo(int x)
    {
        return x > 0 && (x & (x - 1)) == 0;
    }
}
