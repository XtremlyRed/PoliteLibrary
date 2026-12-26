using System.Threading;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for asynchronous <see cref="ThreadPoolExtensions"/> queueing overloads.
/// </summary>
[TestClass]
public sealed class ThreadPoolExtensionsAsyncTests
{
    [TestMethod]
    public async Task QueueUserWorkItemAsync_AllArities_RunDelegatesWithArgumentsAndComplete()
    {
        TaskCompletionSource<string>[] results = Enumerable.Range(0, 9)
            .Select(_ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();

        ThreadPoolExtensions.QueueUserWorkItemAsync(async () => { await Task.Yield(); results[0].TrySetResult("none"); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, async (int a) => { await Task.Yield(); results[1].TrySetResult(a.ToString()); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, "two", async (int a, string b) => { await Task.Yield(); results[2].TrySetResult($"{a}:{b}"); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, async (int a, int b, int c) => { await Task.Yield(); results[3].TrySetResult((a + b + c).ToString()); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, async (int a, int b, int c, int d) => { await Task.Yield(); results[4].TrySetResult((a + b + c + d).ToString()); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, async (int a, int b, int c, int d, int e) => { await Task.Yield(); results[5].TrySetResult((a + b + c + d + e).ToString()); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, async (int a, int b, int c, int d, int e, int f) => { await Task.Yield(); results[6].TrySetResult((a + b + c + d + e + f).ToString()); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, 7, async (int a, int b, int c, int d, int e, int f, int g) => { await Task.Yield(); results[7].TrySetResult((a + b + c + d + e + f + g).ToString()); });
        ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, 7, 8, async (int a, int b, int c, int d, int e, int f, int g, int h) => { await Task.Yield(); results[8].TrySetResult((a + b + c + d + e + f + g + h).ToString()); });

        string[] values = await Task.WhenAll(results.Select(result => result.Task)).WaitAsync(TimeSpan.FromSeconds(5));

        CollectionAssert.AreEqual(
            new[] { "none", "1", "1:two", "6", "10", "15", "21", "28", "36" },
            values);
    }

    [TestMethod]
    public void QueueUserWorkItemAsync_NullInvoker_ThrowsArgumentNullExceptionForEveryArity()
    {
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync((Func<ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, (Func<int, ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, (Func<int, int, ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, (Func<int, int, int, ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, (Func<int, int, int, int, ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, (Func<int, int, int, int, int, ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, (Func<int, int, int, int, int, int, ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, 7, (Func<int, int, int, int, int, int, int, ValueTask>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, 7, 8, (Func<int, int, int, int, int, int, int, int, ValueTask>)null!)));
    }

    [TestMethod]
    public async Task QueueUserWorkItemAsync_WhenDelegateThrows_FaultsTaskForEveryArity()
    {
        TaskCompletionSource[] sources =
        [
            ThreadPoolExtensions.QueueUserWorkItemAsync(() => throw new InvalidOperationException("0")),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, (int a) => ValueTask.FromException(new InvalidOperationException("1"))),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, async (int a, int b) => { await Task.Yield(); throw new InvalidOperationException("2"); }),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, (int a, int b, int c) => throw new InvalidOperationException("3")),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, (int a, int b, int c, int d) => ValueTask.FromException(new InvalidOperationException("4"))),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, async (int a, int b, int c, int d, int e) => { await Task.Yield(); throw new InvalidOperationException("5"); }),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, (int a, int b, int c, int d, int e, int f) => throw new InvalidOperationException("6")),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, 7, (int a, int b, int c, int d, int e, int f, int g) => ValueTask.FromException(new InvalidOperationException("7"))),
            ThreadPoolExtensions.QueueUserWorkItemAsync(1, 2, 3, 4, 5, 6, 7, 8, (int a, int b, int c, int d, int e, int f, int g, int h) => throw new InvalidOperationException("8")),
        ];

        for (int i = 0; i < sources.Length; i++)
        {
            string expectedMessage = i.ToString();
            InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                async () => await sources[i].Task.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.AreEqual(expectedMessage, exception.Message);
            Assert.IsTrue(sources[i].Task.IsFaulted);
        }
    }

    [TestMethod]
    public async Task QueueUserWorkItemAsync_WhenDelegateCancels_FaultsTaskWithOperationCanceledException()
    {
        TaskCompletionSource source = ThreadPoolExtensions.QueueUserWorkItemAsync(async () =>
        {
            await Task.Yield();
            throw new OperationCanceledException("cancelled");
        });

        OperationCanceledException exception = await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            async () => await source.Task.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.AreEqual("cancelled", exception.Message);
        Assert.IsTrue(source.Task.IsFaulted);
        Assert.IsFalse(source.Task.IsCanceled);
    }

    [TestMethod]
    public async Task QueueUserWorkItemAsync_WhenDelegateCompletesSynchronously_CompletesSuccessfully()
    {
        int invocations = 0;
        TaskCompletionSource source = ThreadPoolExtensions.QueueUserWorkItemAsync(() =>
        {
            Interlocked.Increment(ref invocations);
            return ValueTask.CompletedTask;
        });

        await source.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual(1, Volatile.Read(ref invocations));
        Assert.IsTrue(source.Task.IsCompletedSuccessfully);
    }

    private static void AssertNullInvoker(ArgumentNullException exception)
    {
        Assert.AreEqual("invoker", exception.ParamName);
    }
}
