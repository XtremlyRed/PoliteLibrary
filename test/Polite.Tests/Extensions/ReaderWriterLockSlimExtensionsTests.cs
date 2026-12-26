using Polite;
using LockType = Polite.ReaderWriterLockSlimExtensions.LockType;
using ReaderWriterLockSlimToken = Polite.ReaderWriterLockSlimExtensions.ReaderWriterLockSlimToken;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="ReaderWriterLockSlimExtensions"/> and <see cref="ReaderWriterLockSlimToken"/>.
/// </summary>
[TestClass]
public sealed class ReaderWriterLockSlimExtensionsTests
{
    [TestMethod]
    public void UseWriteLock_AcquiresWriteLockAndReleasesOnDispose()
    {
        using ReaderWriterLockSlim lockSlim = new();

        using (ReaderWriterLockSlimToken token = lockSlim.UseWriteLock())
        {
            Assert.AreEqual(LockType.Write, token.LockType);
            Assert.IsTrue(lockSlim.IsWriteLockHeld);
            Assert.IsFalse(lockSlim.IsReadLockHeld);
            Assert.IsFalse(lockSlim.IsUpgradeableReadLockHeld);
        }

        Assert.IsFalse(lockSlim.IsWriteLockHeld);
    }

    [TestMethod]
    public void UseReadLock_AcquiresReadLockAndReleasesOnDispose()
    {
        using ReaderWriterLockSlim lockSlim = new();

        using (ReaderWriterLockSlimToken token = lockSlim.UseReadLock())
        {
            Assert.AreEqual(LockType.Read, token.LockType);
            Assert.IsTrue(lockSlim.IsReadLockHeld);
            Assert.IsFalse(lockSlim.IsWriteLockHeld);
            Assert.IsFalse(lockSlim.IsUpgradeableReadLockHeld);
        }

        Assert.IsFalse(lockSlim.IsReadLockHeld);
    }

    [TestMethod]
    public void UseUpgradeableReadLock_AcquiresUpgradeableLockAndReleasesOnDispose()
    {
        using ReaderWriterLockSlim lockSlim = new();

        using (ReaderWriterLockSlimToken token = lockSlim.UseUpgradeableReadLock())
        {
            Assert.AreEqual(LockType.UpgradeableRead, token.LockType);
            Assert.IsTrue(lockSlim.IsUpgradeableReadLockHeld);
            Assert.IsFalse(lockSlim.IsReadLockHeld);
            Assert.IsFalse(lockSlim.IsWriteLockHeld);
        }

        Assert.IsFalse(lockSlim.IsUpgradeableReadLockHeld);
    }

    [TestMethod]
    public void UseWriteLock_WhenReceiverIsNull_ThrowsArgumentNullException()
    {
        ReaderWriterLockSlim? lockSlim = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => lockSlim!.UseWriteLock());

        Assert.AreEqual("readerWriterLockSlim", exception.ParamName);
        StringAssert.Contains(exception.Message, "readerWriterLockSlim is null");
    }

    [TestMethod]
    public void UseReadLock_WhenReceiverIsNull_ThrowsArgumentNullException()
    {
        ReaderWriterLockSlim? lockSlim = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => lockSlim!.UseReadLock());

        Assert.AreEqual("readerWriterLockSlim", exception.ParamName);
    }

    [TestMethod]
    public void UseUpgradeableReadLock_WhenReceiverIsNull_ThrowsArgumentNullException()
    {
        ReaderWriterLockSlim? lockSlim = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => lockSlim!.UseUpgradeableReadLock());

        Assert.AreEqual("readerWriterLockSlim", exception.ParamName);
    }

    [TestMethod]
    public void UseWriteLock_WhenBodyThrows_ReleasesLock()
    {
        using ReaderWriterLockSlim lockSlim = new();

        Assert.ThrowsExactly<InvalidOperationException>(() =>
        {
            using (lockSlim.UseWriteLock())
            {
                throw new InvalidOperationException("boom");
            }
        });

        Assert.IsFalse(lockSlim.IsWriteLockHeld);
        Assert.IsFalse(lockSlim.IsReadLockHeld);
        Assert.IsFalse(lockSlim.IsUpgradeableReadLockHeld);
    }

    [TestMethod]
    public void UseReadLock_WhenBodyThrows_ReleasesLock()
    {
        using ReaderWriterLockSlim lockSlim = new();

        Assert.ThrowsExactly<InvalidOperationException>(() =>
        {
            using (lockSlim.UseReadLock())
            {
                throw new InvalidOperationException("boom");
            }
        });

        Assert.IsFalse(lockSlim.IsReadLockHeld);
    }

    [TestMethod]
    public void UseUpgradeableReadLock_WhenBodyThrows_ReleasesLock()
    {
        using ReaderWriterLockSlim lockSlim = new();

        Assert.ThrowsExactly<InvalidOperationException>(() =>
        {
            using (lockSlim.UseUpgradeableReadLock())
            {
                throw new InvalidOperationException("boom");
            }
        });

        Assert.IsFalse(lockSlim.IsUpgradeableReadLockHeld);
    }

    [TestMethod]
    public void Token_ExplicitDisposeTwice_ThrowsSynchronizationLockException()
    {
        using ReaderWriterLockSlim lockSlim = new();
        ReaderWriterLockSlimToken token = lockSlim.UseWriteLock();
        IDisposable disposable = token;

        disposable.Dispose();

        Assert.ThrowsExactly<SynchronizationLockException>(() => disposable.Dispose());
        Assert.IsFalse(lockSlim.IsWriteLockHeld);
    }

    [TestMethod]
    public void UseUpgradeableReadLock_CanNestWriteLockOnSameThread()
    {
        using ReaderWriterLockSlim lockSlim = new();

        using (lockSlim.UseUpgradeableReadLock())
        {
            Assert.IsTrue(lockSlim.IsUpgradeableReadLockHeld);

            using (lockSlim.UseWriteLock())
            {
                Assert.IsTrue(lockSlim.IsUpgradeableReadLockHeld);
                Assert.IsTrue(lockSlim.IsWriteLockHeld);
            }

            Assert.IsTrue(lockSlim.IsUpgradeableReadLockHeld);
            Assert.IsFalse(lockSlim.IsWriteLockHeld);
        }

        Assert.IsFalse(lockSlim.IsUpgradeableReadLockHeld);
    }

    [TestMethod]
    public async Task UseReadLock_AllowsConcurrentReaders()
    {
        using ReaderWriterLockSlim lockSlim = new();
        using ManualResetEventSlim firstReaderEntered = new();
        using ManualResetEventSlim releaseFirstReader = new();
        using ManualResetEventSlim secondReaderEntered = new();

        Task firstReader = Task.Run(() =>
        {
            using (lockSlim.UseReadLock())
            {
                firstReaderEntered.Set();
                releaseFirstReader.Wait(TimeSpan.FromSeconds(5));
            }
        });

        Assert.IsTrue(firstReaderEntered.Wait(TimeSpan.FromSeconds(5)));

        Task secondReader = Task.Run(() =>
        {
            using (lockSlim.UseReadLock())
            {
                secondReaderEntered.Set();
            }
        });

        Assert.IsTrue(secondReaderEntered.Wait(TimeSpan.FromSeconds(5)));
        releaseFirstReader.Set();

        await Task.WhenAll(firstReader, secondReader).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsFalse(lockSlim.IsReadLockHeld);
    }

    [TestMethod]
    public async Task UseWriteLock_BlocksReaderUntilWriteLockReleased()
    {
        using ReaderWriterLockSlim lockSlim = new();
        using ManualResetEventSlim writeLockEntered = new();
        using ManualResetEventSlim releaseWriteLock = new();
        TaskCompletionSource readerStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Task writer = Task.Run(() =>
        {
            using (lockSlim.UseWriteLock())
            {
                writeLockEntered.Set();
                releaseWriteLock.Wait(TimeSpan.FromSeconds(5));
            }
        });

        Assert.IsTrue(writeLockEntered.Wait(TimeSpan.FromSeconds(5)));

        Task<bool> reader = Task.Run(() =>
        {
            readerStarted.SetResult();
            using (lockSlim.UseReadLock())
            {
                return lockSlim.IsReadLockHeld;
            }
        });

        await readerStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(50);
        Assert.IsFalse(reader.IsCompleted);

        releaseWriteLock.Set();
        await writer.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(await reader.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [TestMethod]
    public async Task UseWriteLock_BlocksSecondWriterUntilFirstReleased()
    {
        using ReaderWriterLockSlim lockSlim = new();
        using ManualResetEventSlim firstWriterEntered = new();
        using ManualResetEventSlim releaseFirstWriter = new();
        TaskCompletionSource secondWriterStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Task firstWriter = Task.Run(() =>
        {
            using (lockSlim.UseWriteLock())
            {
                firstWriterEntered.Set();
                releaseFirstWriter.Wait(TimeSpan.FromSeconds(5));
            }
        });

        Assert.IsTrue(firstWriterEntered.Wait(TimeSpan.FromSeconds(5)));

        Task<bool> secondWriter = Task.Run(() =>
        {
            secondWriterStarted.SetResult();
            using (lockSlim.UseWriteLock())
            {
                return lockSlim.IsWriteLockHeld;
            }
        });

        await secondWriterStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(50);
        Assert.IsFalse(secondWriter.IsCompleted);

        releaseFirstWriter.Set();
        await firstWriter.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(await secondWriter.WaitAsync(TimeSpan.FromSeconds(5)));
    }
}
