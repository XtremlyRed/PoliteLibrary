using System.Reflection;

namespace Polite.Tests;

[TestClass]
public sealed class SimpleObjectPoolTests
{
    [TestMethod]
    public void DefaultPoolReusesReturnedResettableInstance()
    {
        SimpleObjectPool<DefaultPooledItem>.Register<DefaultPooledItem>();

        AbstractObjectPool<DefaultPooledItem> pool = SimpleObjectPool<DefaultPooledItem>.Shared;

        DefaultPooledItem first = pool.Rent();

        Assert.IsNotNull(first);
        Assert.AreEqual(0, first.ResetCount);

        pool.Return(first);

        Assert.AreEqual(1, first.ResetCount);

        DefaultPooledItem second = pool.Rent();

        Assert.AreSame(first, second);
        Assert.AreEqual(1, second.ResetCount);

        pool.Return(second);

        Assert.AreEqual(2, second.ResetCount);
    }

    [TestMethod]
    public void DefaultPoolCreatesNewInstanceWhenPoolIsEmpty()
    {
        SimpleObjectPool<EmptyPoolItem>.Register<EmptyPoolItem>();

        AbstractObjectPool<EmptyPoolItem> pool = SimpleObjectPool<EmptyPoolItem>.Shared;

        EmptyPoolItem first = pool.Rent();
        EmptyPoolItem second = pool.Rent();

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.AreNotSame(first, second);

        pool.Return(first);
        pool.Return(second);

        EmptyPoolItem[] reused = new[] { pool.Rent(), pool.Rent() };

        Assert.AreEqual(2, reused.Distinct().Count());
        Assert.IsTrue(reused.Contains(first));
        Assert.IsTrue(reused.Contains(second));
    }

    [TestMethod]
    public void DefaultPoolHonorsDefaultMaximumRetained()
    {
        SimpleObjectPool<DefaultCapacityItem>.Register<DefaultCapacityItem>();

        AbstractObjectPool<DefaultCapacityItem> pool = SimpleObjectPool<DefaultCapacityItem>.Shared;
        var maximumRetained = Environment.ProcessorCount * 4;
        var items = new DefaultCapacityItem[maximumRetained + 1];

        for (var i = 0; i < items.Length; i++)
        {
            items[i] = pool.Rent();
        }

        foreach (DefaultCapacityItem item in items)
        {
            pool.Return(item);
        }

        var reused = new DefaultCapacityItem[maximumRetained + 1];

        for (var i = 0; i < reused.Length; i++)
        {
            reused[i] = pool.Rent();
        }

        Assert.AreEqual(maximumRetained, reused.Count(item => items.Contains(item)));
        Assert.AreEqual(1, reused.Count(item => !items.Contains(item)));
    }

    [TestMethod]
    public void UnregisteredTypeThrows()
    {
        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => _ = SimpleObjectPool<UnregisteredItem>.Shared);

        StringAssert.Contains(exception.Message, typeof(UnregisteredItem).FullName!);
        StringAssert.Contains(exception.Message, "has not been registered");
    }

    [TestMethod]
    public void RegisterGenericSupportsDerivedTarget()
    {
        SimpleObjectPool<DerivedBaseItem>.Register<DerivedTargetItem>();

        AbstractObjectPool<DerivedBaseItem> pool = SimpleObjectPool<DerivedBaseItem>.Shared;
        DerivedBaseItem rented = pool.Rent();

        Assert.IsTrue(rented is DerivedTargetItem);

        pool.Return(rented);

        Assert.AreSame(rented, pool.Rent());
    }

    [TestMethod]
    public void RegisterGenericDoesNotReplaceExistingRegistration()
    {
        var instance = new ExistingRegistrationItem();
        var policy = new TestPooledObjectPolicy<ExistingRegistrationItem>(() => instance, maximumRetained: 4);

        SimpleObjectPool<ExistingRegistrationItem>.Register(policy);
        SimpleObjectPool<ExistingRegistrationItem>.Register<ExistingRegistrationItem>();

        AbstractObjectPool<ExistingRegistrationItem> pool = SimpleObjectPool<ExistingRegistrationItem>.Shared;
        ExistingRegistrationItem rented = pool.Rent();

        Assert.AreSame(instance, rented);
        Assert.AreEqual(1, policy.CreateCount);
    }

    [TestMethod]
    public void RegisterGenericOnlyRegistersOnce()
    {
        SimpleObjectPool<RepeatedRegistrationItem>.Register<RepeatedRegistrationItem>();

        AbstractObjectPool<RepeatedRegistrationItem> pool = SimpleObjectPool<RepeatedRegistrationItem>.Shared;

        SimpleObjectPool<RepeatedRegistrationItem>.Register<RepeatedRegistrationItem>();

        Assert.AreSame(pool, SimpleObjectPool<RepeatedRegistrationItem>.Shared);
    }

    [TestMethod]
    public void RegisterPolicyReplacesExistingRegistration()
    {
        SimpleObjectPool<ReplacedRegistrationItem>.Register<ReplacedRegistrationItem>();

        var replacement = new ReplacedRegistrationItem();
        var policy = new TestPooledObjectPolicy<ReplacedRegistrationItem>(() => replacement, maximumRetained: 4);

        SimpleObjectPool<ReplacedRegistrationItem>.Register(policy);

        ReplacedRegistrationItem rented = SimpleObjectPool<ReplacedRegistrationItem>.Shared.Rent();

        Assert.AreSame(replacement, rented);
        Assert.AreEqual(1, policy.CreateCount);
    }

    [TestMethod]
    public void RegisterRejectsNullPolicy()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => SimpleObjectPool<NullPolicyItem>.Register(null!));

        Assert.AreEqual("pooledObjectPolicy", exception.ParamName);
        StringAssert.Contains(exception.Message, "cannot be null");
    }

    [TestMethod]
    public void DefaultPoolSupportsIResettableDefaultResetImplementation()
    {
        SimpleObjectPool<DefaultResettableItem>.Register<DefaultResettableItem>();

        AbstractObjectPool<DefaultResettableItem> pool = SimpleObjectPool<DefaultResettableItem>.Shared;
        DefaultResettableItem first = pool.Rent();

        pool.Return(first);

        DefaultResettableItem second = pool.Rent();

        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void DefaultPoolReturnNullIsIgnored()
    {
        SimpleObjectPool<DefaultNullItem>.Register<DefaultNullItem>();

        AbstractObjectPool<DefaultNullItem> pool = SimpleObjectPool<DefaultNullItem>.Shared;

        pool.Return(null!);

        DefaultNullItem rented = pool.Rent();

        Assert.IsNotNull(rented);
    }

    [TestMethod]
    public void DefaultPooledObjectPolicyResetRejectsNull()
    {
        IPooledObjectPolicy<DefaultPolicyItem> policy = CreateDefaultPolicy<DefaultPolicyItem>();

        Assert.IsFalse(policy.Reset(null!));
    }

    [TestMethod]
    public void DefaultPooledObjectPolicyMaximumRetainedDefaultsAndCanBeConfigured()
    {
        IPooledObjectPolicy<DefaultPolicyItem> policy = CreateDefaultPolicy<DefaultPolicyItem>();

        Assert.AreEqual(Environment.ProcessorCount * 4, policy.MaximumRetained);

        policy.MaximumRetained = 7;

        Assert.AreEqual(7, policy.MaximumRetained);
    }

    [TestMethod]
    public void RegisterSupportsTypeWithoutPublicParameterlessConstructor()
    {
        var instance = new RegisteredItem(0);
        var policy = new TestPooledObjectPolicy<RegisteredItem>(() => instance, maximumRetained: 4);

        SimpleObjectPool<RegisteredItem>.Register(policy);

        AbstractObjectPool<RegisteredItem> pool = SimpleObjectPool<RegisteredItem>.Shared;
        RegisteredItem rented = pool.Rent();

        Assert.AreSame(instance, rented);
        Assert.AreEqual(1, policy.CreateCount);

        pool.Return(rented);

        Assert.AreEqual(1, policy.ResetCount);

        RegisteredItem again = pool.Rent();

        Assert.AreSame(instance, again);
        Assert.AreEqual(1, policy.CreateCount);
    }

    [TestMethod]
    public void RegisterUsesCustomPolicyForTypeWithPublicParameterlessConstructor()
    {
        var instance = new DefaultConstructibleItem();
        var policy = new TestPooledObjectPolicy<DefaultConstructibleItem>(() => instance, maximumRetained: 4);

        SimpleObjectPool<DefaultConstructibleItem>.Register(policy);

        AbstractObjectPool<DefaultConstructibleItem> pool = SimpleObjectPool<DefaultConstructibleItem>.Shared;
        DefaultConstructibleItem rented = pool.Rent();

        Assert.AreSame(instance, rented);
        Assert.AreEqual(1, policy.CreateCount);

        pool.Return(rented);

        Assert.AreEqual(1, policy.ResetCount);
    }

    [TestMethod]
    public void RegisteredPolicyDoesNotRetainWhenResetReturnsFalse()
    {
        var policy = new TestPooledObjectPolicy<NonResettableItem>(() => new NonResettableItem(), maximumRetained: 4) { ResetResult = false };

        SimpleObjectPool<NonResettableItem>.Register(policy);

        AbstractObjectPool<NonResettableItem> pool = SimpleObjectPool<NonResettableItem>.Shared;
        NonResettableItem first = pool.Rent();

        pool.Return(first);

        Assert.AreEqual(1, policy.ResetCount);

        NonResettableItem second = pool.Rent();

        Assert.AreNotSame(first, second);
        Assert.AreEqual(2, policy.CreateCount);
    }

    [TestMethod]
    public void RegisteredPolicyEnforcesMaximumRetained()
    {
        var policy = new TestPooledObjectPolicy<CapacityItem>(() => new CapacityItem(), maximumRetained: 2);

        SimpleObjectPool<CapacityItem>.Register(policy);

        AbstractObjectPool<CapacityItem> pool = SimpleObjectPool<CapacityItem>.Shared;
        CapacityItem[] items = new[] { pool.Rent(), pool.Rent(), pool.Rent() };

        Assert.AreEqual(3, policy.CreateCount);

        foreach (CapacityItem? item in items)
        {
            pool.Return(item);
        }

        Assert.AreEqual(3, policy.ResetCount);

        CapacityItem[] reused = new[] { pool.Rent(), pool.Rent(), pool.Rent() };

        Assert.AreEqual(4, policy.CreateCount);
        Assert.AreEqual(2, reused.Count(item => items.Contains(item)));
        Assert.AreEqual(1, reused.Count(item => !items.Contains(item)));
    }

    [TestMethod]
    public void AbstractObjectPoolReturnRejectsNull()
    {
        var pool = new TestPool(maximumRetained: 2);

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => pool.Return(null!));

        Assert.AreEqual("item", exception.ParamName);
    }

    [TestMethod]
    public void AbstractObjectPoolHonorsOverriddenMaximumRetained()
    {
        var pool = new TestPool(maximumRetained: 2);
        BasePoolItem[] items = new[] { pool.Rent(), pool.Rent(), pool.Rent() };

        foreach (BasePoolItem? item in items)
        {
            pool.Return(item);
        }

        BasePoolItem[] reused = new[] { pool.Rent(), pool.Rent(), pool.Rent() };

        Assert.AreEqual(2, reused.Count(item => items.Contains(item)));
        Assert.AreEqual(1, reused.Count(item => !items.Contains(item)));
    }

    [TestMethod]
    public void AbstractObjectPoolRentsMostRecentlyReturnedInstanceFirst()
    {
        var pool = new TestPool(maximumRetained: 2);
        BasePoolItem first = pool.Rent();
        BasePoolItem second = pool.Rent();

        pool.Return(first);
        pool.Return(second);

        Assert.AreSame(second, pool.Rent());
        Assert.AreSame(first, pool.Rent());
    }

    [TestMethod]
    public void AbstractObjectPoolRentThrowsWhenCreateNewReturnsNull()
    {
        var pool = new NullCreatingPool();

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(pool.Rent);

        StringAssert.Contains(exception.Message, "Failed to create a new instance");
    }

    [TestMethod]
    public void AbstractObjectPoolReturnReleasesLockWhenMaximumRetainedThrows()
    {
        var pool = new ThrowingMaximumRetainedPool();
        BasePoolItem item = pool.Rent();

        Assert.ThrowsExactly<InvalidOperationException>(() => pool.Return(item));

        pool.Return(item);

        Assert.AreSame(item, pool.Rent());
    }

    [TestMethod]
    public void AbstractObjectPoolRentCanRetryAfterCreateNewThrows()
    {
        var pool = new ThrowingCreateNewPool();

        Assert.ThrowsExactly<InvalidOperationException>(pool.Rent);

        BasePoolItem rented = pool.Rent();

        Assert.IsNotNull(rented);
    }

    [TestMethod]
    public async Task ConcurrentRentAndReturnKeepsInstancesDistinct()
    {
        const int count = 32;
        var nextId = 0;
        var policy = new TestPooledObjectPolicy<ConcurrentItem>(() => new ConcurrentItem(Interlocked.Increment(ref nextId)), maximumRetained: 1024);

        SimpleObjectPool<ConcurrentItem>.Register(policy);

        AbstractObjectPool<ConcurrentItem> pool = SimpleObjectPool<ConcurrentItem>.Shared;
        ConcurrentItem[] first = await Task.WhenAll(Enumerable.Range(0, count).Select(_ => Task.Run(() => pool.Rent())));

        Assert.AreEqual(count, first.Distinct().Count());
        Assert.AreEqual(count, first.Select(item => item.Id).Distinct().Count());
        Assert.AreEqual(count, policy.CreateCount);

        await Task.WhenAll(first.Select(item => Task.Run(() => pool.Return(item))));

        Assert.AreEqual(count, policy.ResetCount);

        ConcurrentItem[] second = await Task.WhenAll(Enumerable.Range(0, count).Select(_ => Task.Run(() => pool.Rent())));

        Assert.AreEqual(count, second.Distinct().Count());
        Assert.AreEqual(count, policy.CreateCount);
        Assert.IsTrue(first.All(item => second.Contains(item)));
        Assert.IsTrue(second.All(item => first.Contains(item)));
    }

    [TestMethod]
    public void RegisterNullPolicyLeavesTypeUnregistered()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SimpleObjectPool<NullRegistrationItem>.Register(null!));
        Assert.ThrowsExactly<InvalidOperationException>(() => _ = SimpleObjectPool<NullRegistrationItem>.Shared);
    }

    [TestMethod]
    public void ClosedGenericPoolRegistrationsAreIndependent()
    {
        var firstInstance = new IndependentFirstItem();
        var secondInstance = new IndependentSecondItem();
        var firstPolicy = new TestPooledObjectPolicy<IndependentFirstItem>(() => firstInstance, maximumRetained: 2);
        var secondPolicy = new TestPooledObjectPolicy<IndependentSecondItem>(() => secondInstance, maximumRetained: 2);

        SimpleObjectPool<IndependentFirstItem>.Register(firstPolicy);
        SimpleObjectPool<IndependentSecondItem>.Register(secondPolicy);

        AbstractObjectPool<IndependentFirstItem> firstPool = SimpleObjectPool<IndependentFirstItem>.Shared;
        AbstractObjectPool<IndependentSecondItem> secondPool = SimpleObjectPool<IndependentSecondItem>.Shared;

        Assert.IsFalse(ReferenceEquals(firstPool, secondPool));
        Assert.AreSame(firstInstance, firstPool.Rent());
        Assert.AreSame(secondInstance, secondPool.Rent());
        Assert.AreEqual(1, firstPolicy.CreateCount);
        Assert.AreEqual(1, secondPolicy.CreateCount);
    }

    [TestMethod]
    public void DefaultPolicyCreateReturnsNewInstancesAndResetHandlesResettableObjects()
    {
        IPooledObjectPolicy<DefaultPooledItem> resettablePolicy = CreateDefaultPolicy<DefaultPooledItem>();
        DefaultPooledItem first = resettablePolicy.Create();
        DefaultPooledItem second = resettablePolicy.Create();

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.AreNotSame(first, second);
        Assert.IsTrue(resettablePolicy.Reset(first));
        Assert.AreEqual(1, first.ResetCount);

        IPooledObjectPolicy<DefaultPolicyItem> plainPolicy = CreateDefaultPolicy<DefaultPolicyItem>();
        DefaultPolicyItem plain = plainPolicy.Create();

        Assert.IsNotNull(plain);
        Assert.IsTrue(plainPolicy.Reset(plain));
    }

    [TestMethod]
    public void RegisteredPolicyResetExceptionPreventsRetentionAndPropagates()
    {
        var policy = new ThrowingResetPolicy<ThrowingResetItem>(() => new ThrowingResetItem(), maximumRetained: 2);
        SimpleObjectPool<ThrowingResetItem>.Register(policy);

        AbstractObjectPool<ThrowingResetItem> pool = SimpleObjectPool<ThrowingResetItem>.Shared;
        ThrowingResetItem first = pool.Rent();

        Assert.ThrowsExactly<InvalidOperationException>(() => pool.Return(first));

        ThrowingResetItem second = pool.Rent();

        Assert.AreNotSame(first, second);
        Assert.AreEqual(2, policy.CreateCount);

        policy.ThrowOnReset = false;
        pool.Return(second);

        Assert.AreSame(second, pool.Rent());
        Assert.AreEqual(2, policy.CreateCount);
    }

    [TestMethod]
    public void RegisteredPolicyZeroMaximumRetainedDiscardsReturnedObjects()
    {
        var policy = new TestPooledObjectPolicy<ZeroCapacityItem>(() => new ZeroCapacityItem(), maximumRetained: 0);
        SimpleObjectPool<ZeroCapacityItem>.Register(policy);

        AbstractObjectPool<ZeroCapacityItem> pool = SimpleObjectPool<ZeroCapacityItem>.Shared;
        ZeroCapacityItem first = pool.Rent();

        pool.Return(first);

        ZeroCapacityItem second = pool.Rent();

        Assert.AreNotSame(first, second);
        Assert.AreEqual(2, policy.CreateCount);
        Assert.AreEqual(1, policy.ResetCount);
    }

    [TestMethod]
    public void RegisteredPolicyCreateReturningNullThrowsOnRent()
    {
        var policy = new TestPooledObjectPolicy<NullCreatePolicyItem>(() => null!, maximumRetained: 2);
        SimpleObjectPool<NullCreatePolicyItem>.Register(policy);

        AbstractObjectPool<NullCreatePolicyItem> pool = SimpleObjectPool<NullCreatePolicyItem>.Shared;
        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(pool.Rent);

        StringAssert.Contains(exception.Message, "Failed to create a new instance");
    }

    [TestMethod]
    public void AbstractObjectPoolReturnNullFailureLeavesPoolUsable()
    {
        var pool = new TestPool(maximumRetained: 2);
        BasePoolItem item = pool.Rent();

        Assert.ThrowsExactly<ArgumentNullException>(() => pool.Return(null!));
        pool.Return(item);

        Assert.AreSame(item, pool.Rent());
    }

    [TestMethod]
    public void AbstractObjectPoolDefaultMaximumRetainedMatchesProcessorCount()
    {
        var pool = new DefaultCapacityPool();
        int maximumRetained = Environment.ProcessorCount;
        BasePoolItem[] items = Enumerable.Range(0, maximumRetained + 1).Select(_ => pool.Rent()).ToArray();

        foreach (BasePoolItem item in items)
        {
            pool.Return(item);
        }

        BasePoolItem[] reused = Enumerable.Range(0, maximumRetained + 1).Select(_ => pool.Rent()).ToArray();

        Assert.AreEqual(maximumRetained, reused.Count(item => items.Contains(item)));
        Assert.AreEqual(1, reused.Count(item => !items.Contains(item)));
    }

    [TestMethod]
    public async Task AbstractObjectPoolConcurrentRentCreatesDistinctInstances()
    {
        var pool = new TestPool(maximumRetained: 4);
        BasePoolItem[] rented = await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() => pool.Rent())));

        Assert.AreEqual(64, rented.Distinct().Count());
    }

    [TestMethod]
    public async Task AbstractObjectPoolConcurrentReturnsRespectMaximumRetained()
    {
        var pool = new TestPool(maximumRetained: 4);
        BasePoolItem[] items = Enumerable.Range(0, 32).Select(_ => pool.Rent()).ToArray();

        await Task.WhenAll(items.Select(item => Task.Run(() => pool.Return(item))));

        BasePoolItem[] reused = Enumerable.Range(0, 5).Select(_ => pool.Rent()).ToArray();

        Assert.AreEqual(4, reused.Count(item => items.Contains(item)));
        Assert.AreEqual(1, reused.Count(item => !items.Contains(item)));
    }

    private static IPooledObjectPolicy<T> CreateDefaultPolicy<T>()
        where T : class
    {
        Type policyType = typeof(SimpleObjectPool<T>).GetNestedType("DefaultPooledObjectPolicy`1", BindingFlags.NonPublic)!;
        Type[] typeArguments = policyType.GetGenericArguments().Length == 1 ? new[] { typeof(T) } : new[] { typeof(T), typeof(T) };
        Type closedPolicyType = policyType.MakeGenericType(typeArguments);

        return (IPooledObjectPolicy<T>)Activator.CreateInstance(closedPolicyType, nonPublic: true)!;
    }

    private sealed class TestPooledObjectPolicy<T>(Func<T> factory, int maximumRetained) : IPooledObjectPolicy<T>
        where T : class
    {
        private int createCount;
        private int resetCount;

        public int MaximumRetained { get; set; } = maximumRetained;

        public bool ResetResult { get; set; } = true;

        public int CreateCount => Volatile.Read(ref createCount);

        public int ResetCount => Volatile.Read(ref resetCount);

        public T Create()
        {
            Interlocked.Increment(ref createCount);

            return factory();
        }

        public bool Reset(T obj)
        {
            Interlocked.Increment(ref resetCount);

            return ResetResult;
        }
    }

    private sealed class TestPool(int maximumRetained) : AbstractObjectPool<BasePoolItem>
    {
        protected override int MaximumRetained => maximumRetained;

        protected override BasePoolItem CreateNew()
        {
            return new BasePoolItem();
        }
    }

    private sealed class DefaultCapacityPool : AbstractObjectPool<BasePoolItem>
    {
        protected override BasePoolItem CreateNew()
        {
            return new BasePoolItem();
        }
    }

    private sealed class ThrowingResetPolicy<T>(Func<T> factory, int maximumRetained) : IPooledObjectPolicy<T>
        where T : class
    {
        private int createCount;
        private int resetCount;

        public int MaximumRetained { get; set; } = maximumRetained;

        public bool ThrowOnReset { get; set; } = true;

        public int CreateCount => Volatile.Read(ref createCount);

        public int ResetCount => Volatile.Read(ref resetCount);

        public T Create()
        {
            Interlocked.Increment(ref createCount);

            return factory();
        }

        public bool Reset(T obj)
        {
            Interlocked.Increment(ref resetCount);

            if (ThrowOnReset)
            {
                throw new InvalidOperationException("Reset failed.");
            }

            return true;
        }
    }

    private sealed class NullCreatingPool : AbstractObjectPool<BasePoolItem>
    {
        protected override int MaximumRetained => 2;

        protected override BasePoolItem CreateNew()
        {
            return null!;
        }
    }

    private sealed class ThrowingMaximumRetainedPool : AbstractObjectPool<BasePoolItem>
    {
        private bool throwOnMaximumRetained = true;

        protected override int MaximumRetained
        {
            get
            {
                if (throwOnMaximumRetained)
                {
                    throwOnMaximumRetained = false;
                    throw new InvalidOperationException("MaximumRetained failed.");
                }

                return 2;
            }
        }

        protected override BasePoolItem CreateNew()
        {
            return new BasePoolItem();
        }
    }

    private sealed class ThrowingCreateNewPool : AbstractObjectPool<BasePoolItem>
    {
        private bool throwOnCreate = true;

        protected override int MaximumRetained => 2;

        protected override BasePoolItem CreateNew()
        {
            if (throwOnCreate)
            {
                throwOnCreate = false;
                throw new InvalidOperationException("CreateNew failed.");
            }

            return new BasePoolItem();
        }
    }

    private sealed class DefaultPooledItem : IResettable
    {
        public DefaultPooledItem() { }

        public int ResetCount { get; private set; }

        public void Reset()
        {
            ResetCount++;
        }
    }

    private sealed class EmptyPoolItem
    {
        public EmptyPoolItem() { }
    }

    private sealed class DefaultCapacityItem
    {
        public DefaultCapacityItem() { }
    }

    private sealed class UnregisteredItem
    {
        public UnregisteredItem() { }
    }

    private class DerivedBaseItem
    {
        public DerivedBaseItem() { }
    }

    private sealed class DerivedTargetItem : DerivedBaseItem
    {
        public DerivedTargetItem() { }
    }

    private sealed class ExistingRegistrationItem
    {
        public ExistingRegistrationItem() { }
    }

    private sealed class RepeatedRegistrationItem
    {
        public RepeatedRegistrationItem() { }
    }

    private sealed class ReplacedRegistrationItem
    {
        public ReplacedRegistrationItem() { }
    }

    private sealed class NullPolicyItem
    {
        public NullPolicyItem() { }
    }

    private sealed class DefaultResettableItem : IResettable
    {
        public DefaultResettableItem() { }

        public void Reset() { }
    }

    private sealed class DefaultNullItem
    {
        public DefaultNullItem() { }
    }

    private sealed class DefaultPolicyItem
    {
        public DefaultPolicyItem() { }
    }

    private sealed class RegisteredItem
    {
        public RegisteredItem(int value) { }
    }

    private sealed class DefaultConstructibleItem
    {
        public DefaultConstructibleItem() { }
    }

    private sealed class NonResettableItem
    {
        public NonResettableItem() { }
    }

    private sealed class CapacityItem
    {
        public CapacityItem() { }
    }

    private sealed class BasePoolItem
    {
        public BasePoolItem() { }
    }

    private sealed class ConcurrentItem(int id)
    {
        public int Id { get; } = id;
    }

    private sealed class NullRegistrationItem
    {
        public NullRegistrationItem() { }
    }

    private sealed class IndependentFirstItem
    {
        public IndependentFirstItem() { }
    }

    private sealed class IndependentSecondItem
    {
        public IndependentSecondItem() { }
    }

    private sealed class ThrowingResetItem
    {
        public ThrowingResetItem() { }
    }

    private sealed class ZeroCapacityItem
    {
        public ZeroCapacityItem() { }
    }

    private sealed class NullCreatePolicyItem
    {
        public NullCreatePolicyItem() { }
    }
}
