using System.Threading;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for synchronous <see cref="SynchronizationContextExtensions"/> posting overloads.
/// </summary>
[TestClass]
public sealed class SynchronizationContextExtensionsPostTests
{
    [TestMethod]
    public void Post_AllArities_QueueActionsAndInvokeWithArgumentsInOrder()
    {
        RecordingSynchronizationContext context = new();
        List<object?> results = [];

        context.Post(() => results.Add("none"));
        context.Post(5, (int value) => results.Add(value));
        context.Post(1, "two", (int a, string b) => results.Add($"{a}:{b}"));
        context.Post(1, 2, 3, (int a, int b, int c) => results.Add(a + b + c));
        context.Post(1, 2, 3, 4, (int a, int b, int c, int d) => results.Add(a + b + c + d));
        context.Post(1, 2, 3, 4, 5, (int a, int b, int c, int d, int e) => results.Add(a + b + c + d + e));
        context.Post(1, 2, 3, 4, 5, 6, (int a, int b, int c, int d, int e, int f) => results.Add(a + b + c + d + e + f));
        context.Post(1, 2, 3, 4, 5, 6, 7, (int a, int b, int c, int d, int e, int f, int g) => results.Add(a + b + c + d + e + f + g));

        Assert.AreEqual(8, context.PostCount);
        Assert.AreEqual(0, results.Count);

        context.RunAll();

        CollectionAssert.AreEqual(new object?[] { "none", 5, "1:two", 6, 10, 15, 21, 28 }, results);
    }

    [TestMethod]
    public void Post_NullAction_ThrowsArgumentNullExceptionForEveryArity()
    {
        RecordingSynchronizationContext context = new();

        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(null!)));
        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(1, (Action<int>)null!)));
        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(1, 2, (Action<int, int>)null!)));
        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(1, 2, 3, (Action<int, int, int>)null!)));
        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(1, 2, 3, 4, (Action<int, int, int, int>)null!)));
        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(1, 2, 3, 4, 5, (Action<int, int, int, int, int>)null!)));
        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(1, 2, 3, 4, 5, 6, (Action<int, int, int, int, int, int>)null!)));
        AssertNullAction(Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(1, 2, 3, 4, 5, 6, 7, (Action<int, int, int, int, int, int, int>)null!)));

        Assert.AreEqual(0, context.PostCount);
    }

    [TestMethod]
    public void Post_WithInlineContext_InvokesImmediately()
    {
        InlineSynchronizationContext context = new();
        List<int> values = [];

        context.Post(() => values.Add(0));
        context.Post(5, (int value) => values.Add(value));
        context.Post(1, 2, (int a, int b) => values.Add(a + b));

        CollectionAssert.AreEqual(new[] { 0, 5, 3 }, values);
    }

    [TestMethod]
    public void Post_WithDiscardingContext_DoesNotInvokeAction()
    {
        DiscardingSynchronizationContext context = new();
        bool invoked = false;

        context.Post(() => invoked = true);
        context.Post(5, (int value) => invoked = true);
        context.Post(1, 2, (int a, int b) => invoked = true);

        Assert.IsFalse(invoked);
    }

    [TestMethod]
    public void Post_WhenContextThrows_PropagatesSchedulingException()
    {
        ThrowingSynchronizationContext context = new();
        bool invoked = false;

        InvalidOperationException noArgs = Assert.ThrowsExactly<InvalidOperationException>(() => context.Post(() => invoked = true));
        Assert.AreEqual("post failed", noArgs.Message);

        InvalidOperationException oneArg = Assert.ThrowsExactly<InvalidOperationException>(() => context.Post(5, (int value) => invoked = true));
        Assert.AreEqual("post failed", oneArg.Message);

        InvalidOperationException twoArgs = Assert.ThrowsExactly<InvalidOperationException>(() => context.Post(1, 2, (int a, int b) => invoked = true));
        Assert.AreEqual("post failed", twoArgs.Message);

        Assert.IsFalse(invoked);
    }

    private static void AssertNullAction(ArgumentNullException exception)
    {
        Assert.AreEqual("action", exception.ParamName);
        StringAssert.Contains(exception.Message, "action is null");
    }
}
