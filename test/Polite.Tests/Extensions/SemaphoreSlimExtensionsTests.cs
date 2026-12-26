using System.Reflection;
using Polite;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the internal <c>Polite.SemaphoreSlimExtensions</c> helpers, exercised through reflection.
/// </summary>
[TestClass]
public sealed class SemaphoreSlimExtensionsTests
{
    private static readonly Type SemaphoreExtensionsType = typeof(ReaderWriterLockSlimExtensions)
        .Assembly
        .GetType("Polite.SemaphoreSlimExtensions", throwOnError: true)!;

    [TestMethod]
    public void UseExclusiveLock_AcquiresSemaphoreAndDisposeReleasesOnce()
    {
        using SemaphoreSlim semaphore = new(1, 1);
        IDisposable token = (IDisposable)GetMethod("UseExclusiveLock").Invoke(null, [semaphore])!;

        Assert.AreEqual(0, semaphore.CurrentCount);

        token.Dispose();
        Assert.AreEqual(1, semaphore.CurrentCount);

        token.Dispose();
        Assert.AreEqual(1, semaphore.CurrentCount);
    }

    [TestMethod]
    public async Task UseExclusiveLock_BlocksUntilTokenDisposed()
    {
        using SemaphoreSlim semaphore = new(1, 1);
        IDisposable token = (IDisposable)GetMethod("UseExclusiveLock").Invoke(null, [semaphore])!;

        Task waiter = Task.Run(() => semaphore.Wait());
        await Task.Delay(50);
        Assert.IsFalse(waiter.IsCompleted);

        token.Dispose();
        await waiter.WaitAsync(TimeSpan.FromSeconds(5));

        semaphore.Release();
    }

    [TestMethod]
    public void UseExclusiveLock_WhenSemaphoreNull_ThrowsArgumentNullException()
    {
        TargetInvocationException wrapper = Assert.ThrowsExactly<TargetInvocationException>(
            () => GetMethod("UseExclusiveLock").Invoke(null, [null]));

        Assert.IsInstanceOfType<ArgumentNullException>(wrapper.InnerException);
        Assert.AreEqual("semaphoreSlim", ((ArgumentNullException)wrapper.InnerException!).ParamName);
    }

    [TestMethod]
    public void UseExclusiveLock_WhenSemaphoreDisposed_ThrowsObjectDisposedException()
    {
        SemaphoreSlim semaphore = new(1, 1);
        semaphore.Dispose();

        TargetInvocationException wrapper = Assert.ThrowsExactly<TargetInvocationException>(
            () => GetMethod("UseExclusiveLock").Invoke(null, [semaphore]));

        Assert.IsInstanceOfType<ObjectDisposedException>(wrapper.InnerException);
    }

    [TestMethod]
    public async Task UseExclusiveLockAsync_AcquiresSemaphoreAndDisposeReleasesOnce()
    {
        using SemaphoreSlim semaphore = new(1, 1);
        IDisposable token = await (ValueTask<IDisposable>)GetMethod("UseExclusiveLockAsync").Invoke(null, [semaphore])!;

        Assert.AreEqual(0, semaphore.CurrentCount);

        token.Dispose();
        Assert.AreEqual(1, semaphore.CurrentCount);

        token.Dispose();
        Assert.AreEqual(1, semaphore.CurrentCount);
    }

    [TestMethod]
    public async Task UseExclusiveLockAsync_BlocksUntilTokenDisposed()
    {
        using SemaphoreSlim semaphore = new(1, 1);
        IDisposable token = await (ValueTask<IDisposable>)GetMethod("UseExclusiveLockAsync").Invoke(null, [semaphore])!;

        Task waiter = semaphore.WaitAsync();
        Assert.IsFalse(waiter.IsCompleted);

        token.Dispose();
        await waiter.WaitAsync(TimeSpan.FromSeconds(5));

        semaphore.Release();
    }

    [TestMethod]
    public async Task UseExclusiveLockAsync_WhenSemaphoreNull_ThrowsArgumentNullException()
    {
        ValueTask<IDisposable> valueTask = (ValueTask<IDisposable>)GetMethod("UseExclusiveLockAsync").Invoke(null, [null])!;

        ArgumentNullException exception = await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await valueTask);

        Assert.AreEqual("semaphoreSlim", exception.ParamName);
    }

    [TestMethod]
    public async Task UseExclusiveLockAsync_WhenSemaphoreDisposed_ThrowsObjectDisposedException()
    {
        SemaphoreSlim semaphore = new(1, 1);
        semaphore.Dispose();
        ValueTask<IDisposable> valueTask = (ValueTask<IDisposable>)GetMethod("UseExclusiveLockAsync").Invoke(null, [semaphore])!;

        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(async () => await valueTask);
    }

    [TestMethod]
    public void ExclusiveLock_DefaultToken_DisposeIsNoOp()
    {
        Type lockType = SemaphoreExtensionsType.GetNestedType("ExclusiveLock", BindingFlags.Public)!;
        IDisposable token = (IDisposable)Activator.CreateInstance(lockType)!;

        token.Dispose();
        token.Dispose();
    }

    private static MethodInfo GetMethod(string name)
    {
        return SemaphoreExtensionsType.GetMethod(name, BindingFlags.Public | BindingFlags.Static)!;
    }
}
