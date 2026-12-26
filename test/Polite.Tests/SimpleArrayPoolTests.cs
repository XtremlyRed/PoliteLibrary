using System.Collections.Concurrent;

namespace Polite.Tests;

/// <summary>
/// Verifies the bucketing, caching, capacity, and concurrency behavior of <see cref="SimpleArrayPool{T}"/>.
/// </summary>
[TestClass]
public sealed class SimpleArrayPoolTests
{
    [TestMethod]
    [DataRow(-1)]
    [DataRow(int.MinValue)]
    public void RentNegativeLengthThrowsArgumentOutOfRangeException(int length)
    {
        TestArrayPool<byte> pool = new();

        ArgumentOutOfRangeException exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => pool.Rent(length));

        Assert.AreEqual("length", exception.ParamName);
        Assert.AreEqual(0, pool.CreateCount);
    }

    [TestMethod]
    [DataRow(0, 2)]
    [DataRow(1, 2)]
    [DataRow(2, 2)]
    [DataRow(3, 4)]
    [DataRow(4, 4)]
    [DataRow(5, 8)]
    [DataRow(7, 8)]
    [DataRow(8, 8)]
    [DataRow(9, 16)]
    [DataRow(15, 16)]
    [DataRow(16, 16)]
    [DataRow(17, 32)]
    [DataRow(1023, 1024)]
    [DataRow(1024, 1024)]
    [DataRow(1025, 2048)]
    [DataRow(2048, 2048)]
    [DataRow(2049, 4096)]
    [DataRow(4096, 4096)]
    public void RentRoundsRequestedLengthUpToPowerOfTwoWithMinimumTwo(int requestedLength, int expectedLength)
    {
        TestArrayPool<byte> pool = new();

        byte[] array = pool.Rent(requestedLength);

        Assert.AreEqual(expectedLength, array.Length);
        Assert.AreEqual(1, pool.CreateCount);
        Assert.AreEqual(expectedLength, pool.CreatedLengths.Single());
    }

    [TestMethod]
    public void ReturnNullReturnsFalse()
    {
        TestArrayPool<byte> pool = new();

        Assert.IsFalse(pool.Return(null!));
        Assert.AreEqual(0, pool.CreateCount);
    }

    [TestMethod]
    [DataRow(0, 2)]
    [DataRow(3, 4)]
    [DataRow(5, 8)]
    [DataRow(6, 8)]
    [DataRow(7, 8)]
    [DataRow(9, 16)]
    [DataRow(1023, 1024)]
    public void ReturnRejectsNonPowerOfTwoLengths(int invalidLength, int roundedLength)
    {
        TestArrayPool<byte> pool = new();
        byte[] invalid = new byte[invalidLength];

        Assert.IsFalse(pool.Return(invalid));

        byte[] rented = pool.Rent(roundedLength);

        Assert.AreEqual(roundedLength, rented.Length);
        Assert.AreNotSame(invalid, rented);
        Assert.AreEqual(1, pool.CreateCount);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(8)]
    [DataRow(2048)]
    [DataRow(4096)]
    public void ReturnAcceptsPositivePowerOfTwoLengthsAndReusesSameArray(int length)
    {
        TestArrayPool<byte> pool = new();
        byte[] array = pool.Rent(length);

        Assert.IsTrue(pool.Return(array));
        Assert.AreSame(array, pool.Rent(length));
        Assert.AreEqual(1, pool.CreateCount);
    }

    [TestMethod]
    public void RentAndReturnReuseWithoutClearingArrayContents()
    {
        TestArrayPool<int> pool = new();
        int[] array = pool.Rent(4);
        array[0] = 1;
        array[1] = 2;
        array[2] = 3;
        array[3] = 4;

        Assert.IsTrue(pool.Return(array));

        int[] reused = pool.Rent(4);

        Assert.AreSame(array, reused);
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, reused);
    }

    [TestMethod]
    public void ReturnedArrayIsNotReusedForDifferentBucketSize()
    {
        TestArrayPool<byte> pool = new();
        byte[] four = pool.Rent(4);

        Assert.IsTrue(pool.Return(four));

        byte[] eight = pool.Rent(8);

        Assert.AreEqual(8, eight.Length);
        Assert.AreNotSame(four, eight);
        Assert.AreEqual(2, pool.CreateCount);
        Assert.AreSame(four, pool.Rent(4));
    }

    [TestMethod]
    public void RentPrefersThreadLocalArrayBeforeSharedBucket()
    {
        TestArrayPool<byte> pool = new();
        byte[] first = pool.Rent(8);
        byte[] second = pool.Rent(8);

        Assert.IsTrue(pool.Return(first));
        Assert.IsTrue(pool.Return(second));

        Assert.AreSame(first, pool.Rent(8));
        Assert.AreSame(second, pool.Rent(8));
        Assert.AreEqual(2, pool.CreateCount);
    }

    [TestMethod]
    public void ThreadLocalCacheKeepsIndependentSlotsPerBucketSize()
    {
        TestArrayPool<byte> pool = new();
        byte[] two = new byte[2];
        byte[] four = new byte[4];
        byte[] eight = new byte[8];

        Assert.IsTrue(pool.Return(two));
        Assert.IsTrue(pool.Return(four));
        Assert.IsTrue(pool.Return(eight));

        Assert.AreSame(two, pool.Rent(2));
        Assert.AreSame(four, pool.Rent(4));
        Assert.AreSame(eight, pool.Rent(8));
        Assert.AreEqual(0, pool.CreateCount);
    }

    [TestMethod]
    public async Task SmallArrayReturnedOnOneThreadIsNotVisibleToAnotherThread()
    {
        TestArrayPool<byte> pool = new();
        byte[] array = new byte[8];
        using ManualResetEventSlim returned = new(false);
        using ManualResetEventSlim release = new(false);
        Task<byte[]> worker = Task.Run(() =>
        {
            Assert.IsTrue(pool.Return(array));
            returned.Set();
            release.Wait();
            return pool.Rent(8);
        });

        try
        {
            Assert.IsTrue(returned.Wait(TimeSpan.FromSeconds(10)));

            byte[] fromTestThread = pool.Rent(8);

            Assert.AreNotSame(array, fromTestThread);
            Assert.AreEqual(1, pool.CreateCount);
        }
        finally
        {
            release.Set();
        }

        Assert.AreSame(array, await worker);
        Assert.AreEqual(1, pool.CreateCount);
    }

    [TestMethod]
    [DataRow(2048, false)]
    [DataRow(4096, true)]
    public async Task ThreadLocalCacheLimitSeparatesSmallAndLargeArrays(int length, bool visibleAcrossThreads)
    {
        TestArrayPool<byte> pool = new();
        byte[] array = new byte[length];
        using ManualResetEventSlim returned = new(false);
        using ManualResetEventSlim release = new(false);
        Task worker = Task.Run(() =>
        {
            Assert.IsTrue(pool.Return(array));
            returned.Set();
            release.Wait();
        });

        try
        {
            Assert.IsTrue(returned.Wait(TimeSpan.FromSeconds(10)));

            byte[] fromTestThread = pool.Rent(length);

            if (visibleAcrossThreads)
            {
                Assert.AreSame(array, fromTestThread);
                Assert.AreEqual(0, pool.CreateCount);
            }
            else
            {
                Assert.AreNotSame(array, fromTestThread);
                Assert.AreEqual(1, pool.CreateCount);
            }
        }
        finally
        {
            release.Set();
        }

        await worker;
    }

    [TestMethod]
    public async Task SmallArraySpillsToSharedBucketWhenThreadLocalSlotIsOccupied()
    {
        TestArrayPool<byte> pool = new();
        byte[] first = new byte[8];
        byte[] second = new byte[8];
        using ManualResetEventSlim returned = new(false);
        using ManualResetEventSlim release = new(false);
        Task<byte[]> worker = Task.Run(() =>
        {
            Assert.IsTrue(pool.Return(first));
            Assert.IsTrue(pool.Return(second));
            returned.Set();
            release.Wait();
            return pool.Rent(8);
        });

        try
        {
            Assert.IsTrue(returned.Wait(TimeSpan.FromSeconds(10)));
            Assert.AreSame(second, pool.Rent(8));
            Assert.AreEqual(0, pool.CreateCount);
        }
        finally
        {
            release.Set();
        }

        Assert.AreSame(first, await worker);
        Assert.AreEqual(0, pool.CreateCount);
    }

    [TestMethod]
    public void SharedBucketPreservesLifoOrder()
    {
        TestArrayPool<byte> pool = new();
        byte[] first = pool.Rent(4096);
        byte[] second = pool.Rent(4096);
        byte[] third = pool.Rent(4096);

        Assert.IsTrue(pool.Return(first));
        Assert.IsTrue(pool.Return(second));
        Assert.IsTrue(pool.Return(third));

        Assert.AreSame(third, pool.Rent(4096));
        Assert.AreSame(second, pool.Rent(4096));
        Assert.AreSame(first, pool.Rent(4096));
        Assert.AreEqual(3, pool.CreateCount);
    }

    [TestMethod]
    public void SharedBucketRejectsReturnsBeyondCapacity()
    {
        const int capacity = 256;
        TestArrayPool<byte> pool = new();
        byte[][] arrays = Enumerable.Range(0, capacity + 1).Select(_ => new byte[4096]).ToArray();

        for (int i = 0; i < capacity; i++)
        {
            Assert.IsTrue(pool.Return(arrays[i]));
        }

        Assert.IsFalse(pool.Return(arrays[capacity]));

        for (int i = capacity - 1; i >= 0; i--)
        {
            Assert.AreSame(arrays[i], pool.Rent(4096));
        }

        byte[] extra = pool.Rent(4096);

        Assert.AreEqual(1, pool.CreateCount);
        Assert.IsFalse(arrays.Contains(extra));
    }

    [TestMethod]
    public void SmallArrayReturnAcceptsOneThreadLocalAnd256SharedEntries()
    {
        const int acceptedCapacity = 1 + 256;
        TestArrayPool<byte> pool = new();
        byte[][] arrays = Enumerable.Range(0, acceptedCapacity + 1).Select(_ => new byte[8]).ToArray();

        for (int i = 0; i < acceptedCapacity; i++)
        {
            Assert.IsTrue(pool.Return(arrays[i]));
        }

        Assert.IsFalse(pool.Return(arrays[acceptedCapacity]));
        Assert.AreSame(arrays[0], pool.Rent(8));

        for (int i = acceptedCapacity - 1; i >= 1; i--)
        {
            Assert.AreSame(arrays[i], pool.Rent(8));
        }

        byte[] extra = pool.Rent(8);

        Assert.AreEqual(1, pool.CreateCount);
        Assert.IsFalse(arrays.Contains(extra));
    }

    [TestMethod]
    public void SharedInstanceIsSingletonPerElementType()
    {
        SimpleArrayPool<SharedElement> first = SimpleArrayPool<SharedElement>.Shared;
        SimpleArrayPool<SharedElement> second = SimpleArrayPool<SharedElement>.Shared;

        Assert.IsNotNull(first);
        Assert.AreSame(first, second);
        Assert.IsFalse(ReferenceEquals(SimpleArrayPool<int>.Shared, SimpleArrayPool<long>.Shared));

        SharedElement[] rented = first.Rent(5);

        Assert.AreEqual(8, rented.Length);
        Assert.IsTrue(first.Return(rented));
        Assert.AreSame(rented, first.Rent(5));
    }

    [TestMethod]
    public void CreateOverrideSuppliesCustomArrays()
    {
        TestArrayPool<int> pool = new(targetLength => Enumerable.Repeat(42, targetLength).ToArray());

        int[] first = pool.Rent(5);

        Assert.AreEqual(8, first.Length);
        Assert.IsTrue(first.All(value => value == 42));
        Assert.IsTrue(pool.Return(first));

        int[] second = pool.Rent(5);

        Assert.AreSame(first, second);
        Assert.AreEqual(1, pool.CreateCount);
    }

    [TestMethod]
    [DataRow(16)]
    [DataRow(4096)]
    public async Task ConcurrentRentAndReturnMaintainsPoolIntegrity(int length)
    {
        const int workerCount = 8;
        const int iterations = 100;
        TestArrayPool<byte> pool = new();
        Task[] workers = Enumerable.Range(0, workerCount).Select(_ => Task.Run(() =>
        {
            for (int i = 0; i < iterations; i++)
            {
                byte[] array = pool.Rent(length);

                Assert.AreEqual(length, array.Length);
                Assert.IsTrue(pool.Return(array));
            }
        })).ToArray();

        await Task.WhenAll(workers);

        Assert.IsTrue(pool.CreateCount <= workerCount);
    }

    [TestMethod]
    public async Task ConcurrentLargeArrayReturnsRespectBucketCapacityAndReuseDistinctArrays()
    {
        const int length = 4096;
        const int capacity = 256;
        TestArrayPool<byte> pool = new();
        byte[][] arrays = Enumerable.Range(0, capacity + 44).Select(_ => new byte[length]).ToArray();
        ConcurrentBag<byte[]> accepted = [];

        bool[] results = await Task.WhenAll(arrays.Select(array => Task.Run(() =>
        {
            bool returned = pool.Return(array);

            if (returned)
            {
                accepted.Add(array);
            }

            return returned;
        })));

        Assert.AreEqual(capacity, results.Count(static result => result));
        Assert.AreEqual(capacity, accepted.Count);

        byte[][] rented = await Task.WhenAll(Enumerable.Range(0, capacity).Select(_ => Task.Run(() => pool.Rent(length))));
        HashSet<byte[]> acceptedSet = accepted.ToHashSet();

        Assert.AreEqual(capacity, rented.Distinct().Count());
        Assert.IsTrue(rented.All(array => acceptedSet.Contains(array)));
        Assert.IsTrue(acceptedSet.SetEquals(rented));
        Assert.AreEqual(0, pool.CreateCount);

        byte[] extra = pool.Rent(length);

        Assert.AreEqual(1, pool.CreateCount);
        Assert.IsFalse(acceptedSet.Contains(extra));
    }

    private sealed class TestArrayPool<T>(Func<int, T[]>? createOverride = null) : SimpleArrayPool<T>
    {
        private readonly List<int> createdLengths = [];
        private int createCount;

        public int CreateCount => Volatile.Read(ref createCount);

        public int[] CreatedLengths
        {
            get
            {
                lock (createdLengths)
                {
                    return createdLengths.ToArray();
                }
            }
        }

        protected override T[] Create(int targetLength)
        {
            Interlocked.Increment(ref createCount);

            lock (createdLengths)
            {
                createdLengths.Add(targetLength);
            }

            return createOverride is null ? new T[targetLength] : createOverride(targetLength);
        }
    }

    private sealed class SharedElement
    {
        public SharedElement() { }
    }
}
