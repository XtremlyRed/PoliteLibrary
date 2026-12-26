using System.Threading;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for synchronous <see cref="ThreadPoolExtensions"/> queueing overloads.
/// </summary>
[TestClass]
public sealed class ThreadPoolExtensionsSyncTests
{
    [TestMethod]
    public async Task QueueUserWorkItem_AllArities_InvokeCallbacksWithArguments()
    {
        TaskCompletionSource<string>[] results = Enumerable.Range(0, 9)
            .Select(_ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();

        ThreadPoolExtensions.QueueUserWorkItem(() => results[0].TrySetResult("none"));
        ThreadPoolExtensions.QueueUserWorkItem(1, (int a) => results[1].TrySetResult(a.ToString()));
        ThreadPoolExtensions.QueueUserWorkItem(1, "two", (int a, string b) => results[2].TrySetResult($"{a}:{b}"));
        ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, (int a, int b, int c) => results[3].TrySetResult((a + b + c).ToString()));
        ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, (int a, int b, int c, int d) => results[4].TrySetResult((a + b + c + d).ToString()));
        ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, (int a, int b, int c, int d, int e) => results[5].TrySetResult((a + b + c + d + e).ToString()));
        ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, 6, (int a, int b, int c, int d, int e, int f) => results[6].TrySetResult((a + b + c + d + e + f).ToString()));
        ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, 6, 7, (int a, int b, int c, int d, int e, int f, int g) => results[7].TrySetResult((a + b + c + d + e + f + g).ToString()));
        ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, 6, 7, 8, (int a, int b, int c, int d, int e, int f, int g, int h) => results[8].TrySetResult((a + b + c + d + e + f + g + h).ToString()));

        string[] values = await Task.WhenAll(results.Select(result => result.Task)).WaitAsync(TimeSpan.FromSeconds(5));

        CollectionAssert.AreEqual(
            new[] { "none", "1", "1:two", "6", "10", "15", "21", "28", "36" },
            values);
    }

    [TestMethod]
    public void QueueUserWorkItem_NullInvoker_ThrowsArgumentNullExceptionForEveryArity()
    {
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem((Action)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, (Action<int>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, 2, (Action<int, int>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, (Action<int, int, int>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, (Action<int, int, int, int>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, (Action<int, int, int, int, int>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, 6, (Action<int, int, int, int, int, int>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, 6, 7, (Action<int, int, int, int, int, int, int>)null!)));
        AssertNullInvoker(Assert.ThrowsExactly<ArgumentNullException>(() => ThreadPoolExtensions.QueueUserWorkItem(1, 2, 3, 4, 5, 6, 7, 8, (Action<int, int, int, int, int, int, int, int>)null!)));
    }

    private static void AssertNullInvoker(ArgumentNullException exception)
    {
        Assert.AreEqual("invoker", exception.ParamName);
    }
}
