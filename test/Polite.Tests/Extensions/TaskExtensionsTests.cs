using System.Runtime.CompilerServices;
using TaskExtensions = System.Threading.TaskExtensions;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="TaskExtensions"/>.
/// </summary>
[TestClass]
public sealed class TaskExtensionsTests
{
    [TestMethod]
    public async Task GetAwaiter_OnTaskCompletionSource_ReturnsConfiguredAwaiterWithResult()
    {
        TaskCompletionSource<int> source = new();
        source.SetResult(42);

        ConfiguredTaskAwaitable<int>.ConfiguredTaskAwaiter awaiter = source.GetAwaiter();

        Assert.IsTrue(awaiter.IsCompleted);
        Assert.AreEqual(42, awaiter.GetResult());
        Assert.AreEqual(42, await source);
    }

    [TestMethod]
    public void GetAwaiter_OnTaskCompletionSource_WhenNull_ThrowsArgumentNullException()
    {
        TaskCompletionSource<int>? source = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => TaskExtensions.GetAwaiter(source!));

        Assert.AreEqual("taskCompletionSource", exception.ParamName);
    }

    [TestMethod]
    public async Task GetAwaiter_OnTaskCompletionSourceArray_ReturnsResultsInOrder()
    {
        TaskCompletionSource<int> first = new();
        TaskCompletionSource<int> second = new();
        TaskCompletionSource<int> third = new();
        TaskCompletionSource<int>[] sources = [first, second, third];

        Task<int[]> combined = Task.Run(async () => await sources);

        first.SetResult(1);
        second.SetResult(2);
        third.SetResult(3);

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, await combined.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [TestMethod]
    public async Task GetAwaiter_OnEmptyTaskCompletionSourceArray_ReturnsEmptyArray()
    {
        TaskCompletionSource<int>[] sources = [];

        int[] results = await sources;

        Assert.AreEqual(0, results.Length);
    }

    [TestMethod]
    public void GetAwaiter_OnTaskCompletionSourceArray_WhenNull_ThrowsArgumentNullException()
    {
        TaskCompletionSource<int>[]? sources = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => TaskExtensions.GetAwaiter(sources!));

        Assert.AreEqual("taskCompletionSources", exception.ParamName);
    }

    [TestMethod]
    public async Task GetAwaiter_OnTaskCompletionSourceSequence_ReturnsResultsInEnumerationOrder()
    {
        TaskCompletionSource<string> first = new();
        TaskCompletionSource<string> second = new();
        IEnumerable<TaskCompletionSource<string>> sources = new List<TaskCompletionSource<string>> { first, second };

        Task<string[]> combined = Task.Run(async () => await sources);

        second.SetResult("second");
        first.SetResult("first");

        CollectionAssert.AreEqual(new[] { "first", "second" }, await combined.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [TestMethod]
    public void GetAwaiter_OnTaskCompletionSourceSequence_WhenNull_ThrowsArgumentNullException()
    {
        IEnumerable<TaskCompletionSource<int>>? sources = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => TaskExtensions.GetAwaiter(sources!));

        Assert.AreEqual("taskCompletionSources", exception.ParamName);
    }

    [TestMethod]
    public async Task GetAwaiter_OnTimeSpan_AwaitsDelay()
    {
        await TimeSpan.FromMilliseconds(20);
    }

    [TestMethod]
    public void GetAwaiter_OnTimeSpan_WhenDelayBelowNegativeOneMillisecond_ThrowsArgumentOutOfRangeException()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TaskExtensions.GetAwaiter(TimeSpan.FromMilliseconds(-2)));
    }

    [TestMethod]
    public async Task GetAwaiter_OnTaskSequence_WaitsForAllTasks()
    {
        TaskCompletionSource first = new();
        TaskCompletionSource second = new();
        Task[] tasks = [first.Task, second.Task];
        bool completed = false;

        Task waiter = Task.Run(async () =>
        {
            await tasks;
            completed = true;
        });

        await Task.Delay(25);
        Assert.IsFalse(completed);

        first.SetResult();
        second.SetResult();

        await waiter.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(completed);
    }

    [TestMethod]
    public void GetAwaiter_OnTaskSequence_WhenNull_ThrowsArgumentNullException()
    {
        IEnumerable<Task>? tasks = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => TaskExtensions.GetAwaiter(tasks!));

        Assert.AreEqual("tasks", exception.ParamName);
    }

    [TestMethod]
    public async Task GetAwaiter_OnTaskSequence_WhenTaskFaults_PropagatesException()
    {
        Task[] tasks = [Task.CompletedTask, Task.FromException(new InvalidOperationException("faulted"))];

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await tasks);
    }

    [TestMethod]
    public async Task GetAwaiter_OnGenericTaskSequence_ReturnsResultsInOrder()
    {
        Task<int>[] tasks = [Task.FromResult(10), Task.FromResult(20), Task.FromResult(30)];

        int[] results = await tasks;

        CollectionAssert.AreEqual(new[] { 10, 20, 30 }, results);
    }

    [TestMethod]
    public void GetAwaiter_OnGenericTaskSequence_WhenNull_ThrowsArgumentNullException()
    {
        IEnumerable<Task<int>>? tasks = null;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(() => TaskExtensions.GetAwaiter(tasks!));

        Assert.AreEqual("tasks", exception.ParamName);
    }

    [TestMethod]
    public async Task GetAwaiter_OnGenericTaskSequence_WhenTaskFaults_PropagatesException()
    {
        IEnumerable<Task<int>> tasks = new[] { Task.FromResult(1), Task.FromException<int>(new InvalidOperationException("faulted")) };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await tasks);
    }

    [TestMethod]
    public async Task SafeDelayAsync_WhenDelayCompletes_ReturnsTrue()
    {
        Assert.IsTrue(await TaskExtensions.SafeDelayAsync(TimeSpan.Zero));
        Assert.IsTrue(await TaskExtensions.SafeDelayAsync(TimeSpan.FromMilliseconds(10)));
    }

    [TestMethod]
    public async Task SafeDelayAsync_WhenTokenAlreadyCanceled_ReturnsFalse()
    {
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();

        bool result = await TaskExtensions.SafeDelayAsync(TimeSpan.FromSeconds(5), cancellationTokenSource.Token);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public async Task SafeDelayAsync_WhenTokenCanceledDuringDelay_ReturnsFalse()
    {
        using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMilliseconds(30));

        bool result = await TaskExtensions.SafeDelayAsync(TimeSpan.FromSeconds(10), cancellationTokenSource.Token);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public async Task SafeDelayAsync_WhenDelayIsInvalid_ReturnsFalse()
    {
        Assert.IsFalse(await TaskExtensions.SafeDelayAsync(TimeSpan.FromMilliseconds(-2)));
    }

    [TestMethod]
    public async Task SafeDelayAsync_WhenTokenIsDefault_UsesUncancellableDelay()
    {
        Assert.IsTrue(await TaskExtensions.SafeDelayAsync(TimeSpan.Zero, default));
    }
}
