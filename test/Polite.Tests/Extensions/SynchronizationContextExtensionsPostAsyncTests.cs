using System.Threading;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for asynchronous <see cref="SynchronizationContextExtensions"/> posting overloads.
/// </summary>
[TestClass]
public sealed class SynchronizationContextExtensionsPostAsyncTests
{
    [TestMethod]
    public async Task PostAsync_AllArities_RunDelegatesAndCompleteSuccessfully()
    {
        RecordingSynchronizationContext context = new();
        List<object?> results = [];

        TaskCompletionSource source0 = context.PostAsync(async () => { results.Add("none"); await Task.Yield(); });
        TaskCompletionSource source1 = context.PostAsync(5, async (int value) => { results.Add(value); await Task.Yield(); });
        TaskCompletionSource source2 = context.PostAsync(1, "two", async (int a, string b) => { results.Add($"{a}:{b}"); await Task.Yield(); });
        TaskCompletionSource source3 = context.PostAsync(1, 2, 3, async (int a, int b, int c) => { results.Add(a + b + c); await Task.Yield(); });
        TaskCompletionSource source4 = context.PostAsync(1, 2, 3, 4, async (int a, int b, int c, int d) => { results.Add(a + b + c + d); await Task.Yield(); });
        TaskCompletionSource source5 = context.PostAsync(1, 2, 3, 4, 5, async (int a, int b, int c, int d, int e) => { results.Add(a + b + c + d + e); await Task.Yield(); });
        TaskCompletionSource source6 = context.PostAsync(1, 2, 3, 4, 5, 6, async (int a, int b, int c, int d, int e, int f) => { results.Add(a + b + c + d + e + f); await Task.Yield(); });
        TaskCompletionSource source7 = context.PostAsync(1, 2, 3, 4, 5, 6, 7, async (int a, int b, int c, int d, int e, int f, int g) => { results.Add(a + b + c + d + e + f + g); await Task.Yield(); });

        Assert.AreEqual(8, context.PostCount);
        Assert.AreEqual(0, results.Count);
        Assert.IsFalse(source0.Task.IsCompleted);

        context.RunAll();

        TaskCompletionSource[] sources = [source0, source1, source2, source3, source4, source5, source6, source7];
        await Task.WhenAll(sources.Select(source => source.Task)).WaitAsync(TimeSpan.FromSeconds(5));

        CollectionAssert.AreEqual(new object?[] { "none", 5, "1:two", 6, 10, 15, 21, 28 }, results);
        Assert.IsTrue(sources.All(source => source.Task.IsCompletedSuccessfully));
    }

    [TestMethod]
    public void PostAsync_NullFunc_ThrowsArgumentNullExceptionForEveryArity()
    {
        RecordingSynchronizationContext context = new();

        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync((Func<ValueTask>)null!)));
        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync(1, (Func<int, ValueTask>)null!)));
        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync(1, 2, (Func<int, int, ValueTask>)null!)));
        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync(1, 2, 3, (Func<int, int, int, ValueTask>)null!)));
        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync(1, 2, 3, 4, (Func<int, int, int, int, ValueTask>)null!)));
        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync(1, 2, 3, 4, 5, (Func<int, int, int, int, int, ValueTask>)null!)));
        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync(1, 2, 3, 4, 5, 6, (Func<int, int, int, int, int, int, ValueTask>)null!)));
        AssertNullFunc(Assert.ThrowsExactly<ArgumentNullException>(() => context.PostAsync(1, 2, 3, 4, 5, 6, 7, (Func<int, int, int, int, int, int, int, ValueTask>)null!)));

        Assert.AreEqual(0, context.PostCount);
    }

    [TestMethod]
    public async Task PostAsync_WhenDelegateThrows_FaultsTaskForEveryArity()
    {
        RecordingSynchronizationContext context = new();

        TaskCompletionSource[] sources =
        [
            context.PostAsync(() => throw new InvalidOperationException("0")),
            context.PostAsync(1, (int value) => ValueTask.FromException(new InvalidOperationException("1"))),
            context.PostAsync(1, 2, async (int a, int b) => { await Task.Yield(); throw new InvalidOperationException("2"); }),
            context.PostAsync(1, 2, 3, (int a, int b, int c) => throw new InvalidOperationException("3")),
            context.PostAsync(1, 2, 3, 4, (int a, int b, int c, int d) => ValueTask.FromException(new InvalidOperationException("4"))),
            context.PostAsync(1, 2, 3, 4, 5, async (int a, int b, int c, int d, int e) => { await Task.Yield(); throw new InvalidOperationException("5"); }),
            context.PostAsync(1, 2, 3, 4, 5, 6, (int a, int b, int c, int d, int e, int f) => throw new InvalidOperationException("6")),
            context.PostAsync(1, 2, 3, 4, 5, 6, 7, (int a, int b, int c, int d, int e, int f, int g) => ValueTask.FromException(new InvalidOperationException("7"))),
        ];

        context.RunAll();

        for (int i = 0; i < sources.Length; i++)
        {
            string expectedMessage = i.ToString();
            InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                async () => await sources[i].Task.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.AreEqual(expectedMessage, exception.Message);
        }

        Assert.IsTrue(sources.All(source => source.Task.IsFaulted));
    }

    [TestMethod]
    public async Task PostAsync_WhenDelegateCancels_FaultsTaskWithOperationCanceledException()
    {
        RecordingSynchronizationContext context = new();
        TaskCompletionSource source = context.PostAsync(async () =>
        {
            await Task.Yield();
            throw new OperationCanceledException("cancelled");
        });

        context.RunAll();

        OperationCanceledException exception = await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            async () => await source.Task.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.AreEqual("cancelled", exception.Message);
        Assert.IsTrue(source.Task.IsFaulted);
        Assert.IsFalse(source.Task.IsCanceled);
    }

    [TestMethod]
    public void PostAsync_WhenDelegateCompletesSynchronously_CompletesInline()
    {
        InlineSynchronizationContext context = new();
        int callCount = 0;

        TaskCompletionSource parameterless = context.PostAsync(() =>
        {
            callCount++;
            return ValueTask.CompletedTask;
        });
        TaskCompletionSource parameterized = context.PostAsync(5, (int value) =>
        {
            callCount++;
            return ValueTask.CompletedTask;
        });

        Assert.AreEqual(2, callCount);
        Assert.IsTrue(parameterless.Task.IsCompletedSuccessfully);
        Assert.IsTrue(parameterized.Task.IsCompletedSuccessfully);
    }

    [TestMethod]
    public void PostAsync_WhenContextThrows_PropagatesSchedulingException()
    {
        ThrowingSynchronizationContext context = new();

        InvalidOperationException parameterless = Assert.ThrowsExactly<InvalidOperationException>(
            () => context.PostAsync(() => ValueTask.CompletedTask));
        Assert.AreEqual("post failed", parameterless.Message);

        InvalidOperationException parameterized = Assert.ThrowsExactly<InvalidOperationException>(
            () => context.PostAsync(5, (int value) => ValueTask.CompletedTask));
        Assert.AreEqual("post failed", parameterized.Message);
    }

    [TestMethod]
    public void PostAsync_WhenContextDiscards_ReturnsIncompleteTask()
    {
        DiscardingSynchronizationContext context = new();

        TaskCompletionSource parameterless = context.PostAsync(() => ValueTask.CompletedTask);
        TaskCompletionSource parameterized = context.PostAsync(5, (int value) => ValueTask.CompletedTask);

        Assert.IsFalse(parameterless.Task.IsCompleted);
        Assert.IsFalse(parameterized.Task.IsCompleted);
    }

    private static void AssertNullFunc(ArgumentNullException exception)
    {
        Assert.AreEqual("funcTask", exception.ParamName);
        StringAssert.Contains(exception.Message, "funcTask is null");
    }
}
