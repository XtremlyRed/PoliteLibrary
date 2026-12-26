using System.Collections;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the generic synchronous and asynchronous iteration helpers in <see cref="EnumerableExtensions"/>.
/// </summary>
[TestClass]
public sealed class EnumerableExtensionsIterationTests
{
    [TestMethod]
    public void ForEach_Generic_InvokesActionForListReadOnlyListAndIterator()
    {
        List<int> arrayResults = [];
        List<int> readOnlyResults = [];
        List<int> iteratorResults = [];

        int[] array = [1, 2, 3];
        ReadOnlyListOnly<int> readOnly = new(1, 2, 3);
        IEnumerable<int> iterator = EnumerableTestData.Enumerate(1, 2, 3);

        array.ForEach(item => arrayResults.Add(item));
        readOnly.ForEach(item => readOnlyResults.Add(item));
        iterator.ForEach(item => iteratorResults.Add(item));

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, arrayResults);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, readOnlyResults);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, iteratorResults);
    }

    [TestMethod]
    public void ForEach_GenericIndexed_UsesZeroBasedIndexesForListLikeSources()
    {
        List<(int Value, int Index)> arrayResults = [];
        List<(int Value, int Index)> readOnlyResults = [];
        int[] array = [10, 20, 30];
        ReadOnlyListOnly<int> readOnly = new(10, 20, 30);

        array.ForEach((item, index) => arrayResults.Add((item, index)));
        readOnly.ForEach((item, index) => readOnlyResults.Add((item, index)));

        CollectionAssert.AreEqual(new[] { (10, 0), (20, 1), (30, 2) }, arrayResults);
        CollectionAssert.AreEqual(new[] { (10, 0), (20, 1), (30, 2) }, readOnlyResults);
    }

    [TestMethod]
    public void ForEach_GenericIndexed_ForIteratorStartsAtOne()
    {
        List<(int Value, int Index)> results = [];
        IEnumerable<int> iterator = EnumerableTestData.Enumerate(10, 20, 30);

        iterator.ForEach((item, index) => results.Add((item, index)));

        CollectionAssert.AreEqual(new[] { (10, 1), (20, 2), (30, 3) }, results);
    }

    [TestMethod]
    public void ForEach_Generic_WhenSourceOrActionIsNull_DoesNothing()
    {
        IEnumerable<int>? nullSource = null;
        int[] source = [1, 2, 3];

        nullSource!.ForEach(item => Assert.Fail("The action must not be invoked."));
        nullSource!.ForEach((item, index) => Assert.Fail("The action must not be invoked."));
        source.ForEach((Action<int>)null!);
        source.ForEach((Action<int, int>)null!);
    }

    [TestMethod]
    public void ForEach_Generic_WhenActionThrows_PropagatesException()
    {
        int[] source = [1, 2, 3];

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => source.ForEach(item => throw new InvalidOperationException($"failed:{item}")));

        Assert.AreEqual("failed:1", exception.Message);
    }

    [TestMethod]
    public async Task ForEachAsync_Generic_AwaitsElementsSequentiallyInOrder()
    {
        List<int> results = [];
        int active = 0;
        int maxActive = 0;
        int[] source = [1, 2, 3];

        await source.ForEachAsync(async item =>
        {
            int current = Interlocked.Increment(ref active);
            maxActive = Math.Max(maxActive, current);
            await Task.Delay(5);
            results.Add(item);
            Interlocked.Decrement(ref active);
        });

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, results);
        Assert.AreEqual(1, maxActive);
    }

    [TestMethod]
    public async Task ForEachAsync_GenericIndexed_UsesZeroBasedIndexesForListLikeSources()
    {
        List<(int Value, int Index)> arrayResults = [];
        List<(int Value, int Index)> readOnlyResults = [];
        int[] array = [10, 20, 30];
        ReadOnlyListOnly<int> readOnly = new(10, 20, 30);

        await array.ForEachAsync((item, index) =>
        {
            arrayResults.Add((item, index));
            return Task.CompletedTask;
        });
        await readOnly.ForEachAsync((item, index) =>
        {
            readOnlyResults.Add((item, index));
            return Task.CompletedTask;
        });

        CollectionAssert.AreEqual(new[] { (10, 0), (20, 1), (30, 2) }, arrayResults);
        CollectionAssert.AreEqual(new[] { (10, 0), (20, 1), (30, 2) }, readOnlyResults);
    }

    [TestMethod]
    public async Task ForEachAsync_GenericIndexed_ForIteratorStartsAtOne()
    {
        List<(int Value, int Index)> results = [];
        IEnumerable<int> iterator = EnumerableTestData.Enumerate(10, 20, 30);

        await iterator.ForEachAsync((item, index) =>
        {
            results.Add((item, index));
            return Task.CompletedTask;
        });

        CollectionAssert.AreEqual(new[] { (10, 1), (20, 2), (30, 3) }, results);
    }

    [TestMethod]
    public async Task ForEachAsync_Generic_WhenSourceOrActionIsNull_CompletesWithoutProcessing()
    {
        IEnumerable<int>? nullSource = null;
        int[] source = [1, 2, 3];

        await nullSource!.ForEachAsync(item =>
        {
            Assert.Fail("The action must not be invoked.");
            return Task.CompletedTask;
        });
        await nullSource!.ForEachAsync((item, index) =>
        {
            Assert.Fail("The action must not be invoked.");
            return Task.CompletedTask;
        });
        await source.ForEachAsync((Func<int, Task>)null!);
        await source.ForEachAsync((Func<int, int, Task>)null!);
    }

    [TestMethod]
    public async Task ForEachAsync_Generic_WhenActionFaults_PropagatesException()
    {
        int[] source = [1, 2, 3];

        InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => source.ForEachAsync(item => item == 2
                ? Task.FromException(new InvalidOperationException("failed"))
                : Task.CompletedTask));

        Assert.AreEqual("failed", exception.Message);
    }

    [TestMethod]
    public void ForEach_NonGeneric_HandlesListAndIterator()
    {
        List<object?> listResults = [];
        List<object?> iteratorResults = [];
        IEnumerable list = new ArrayList { "a", "b" };
        IEnumerable iterator = EnumerableTestData.EnumerateObjects("x", "y");

        list.ForEach(item => listResults.Add(item));
        iterator.ForEach(item => iteratorResults.Add(item));

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, listResults);
        CollectionAssert.AreEqual(new object?[] { "x", "y" }, iteratorResults);
    }

    [TestMethod]
    public void ForEach_NonGenericIndexed_UsesZeroBasedIndexesForListAndIterator()
    {
        List<(object? Value, int Index)> listResults = [];
        List<(object? Value, int Index)> iteratorResults = [];
        IEnumerable list = new ArrayList { "a", "b" };
        IEnumerable iterator = EnumerableTestData.EnumerateObjects("x", "y");

        list.ForEach((item, index) => listResults.Add((item, index)));
        iterator.ForEach((item, index) => iteratorResults.Add((item, index)));

        CollectionAssert.AreEqual(new (object?, int)[] { ("a", 0), ("b", 1) }, listResults);
        CollectionAssert.AreEqual(new (object?, int)[] { ("x", 0), ("y", 1) }, iteratorResults);
    }

    [TestMethod]
    public void ForEach_NonGeneric_WhenSourceOrActionIsNull_DoesNothing()
    {
        IEnumerable? nullSource = null;
        IEnumerable source = new ArrayList { 1 };

        nullSource!.ForEach(item => Assert.Fail("The action must not be invoked."));
        nullSource!.ForEach((item, index) => Assert.Fail("The action must not be invoked."));
        source.ForEach((Action<object?>)null!);
        source.ForEach((Action<object?, int>)null!);
    }

    [TestMethod]
    public async Task ForEachAsync_NonGeneric_HandlesListAndIterator()
    {
        List<object?> listResults = [];
        List<object?> iteratorResults = [];
        IEnumerable list = new ArrayList { "a", "b" };
        IEnumerable iterator = EnumerableTestData.EnumerateObjects("x", "y");

        await list.ForEachAsync(item =>
        {
            listResults.Add(item);
            return Task.CompletedTask;
        });
        await iterator.ForEachAsync(item =>
        {
            iteratorResults.Add(item);
            return Task.CompletedTask;
        });

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, listResults);
        CollectionAssert.AreEqual(new object?[] { "x", "y" }, iteratorResults);
    }

    [TestMethod]
    public async Task ForEachAsync_NonGenericIndexed_UsesZeroBasedIndexesForListAndIterator()
    {
        List<(object? Value, int Index)> listResults = [];
        List<(object? Value, int Index)> iteratorResults = [];
        IEnumerable list = new ArrayList { "a", "b" };
        IEnumerable iterator = EnumerableTestData.EnumerateObjects("x", "y");

        await list.ForEachAsync((item, index) =>
        {
            listResults.Add((item, index));
            return Task.CompletedTask;
        });
        await iterator.ForEachAsync((item, index) =>
        {
            iteratorResults.Add((item, index));
            return Task.CompletedTask;
        });

        CollectionAssert.AreEqual(new (object?, int)[] { ("a", 0), ("b", 1) }, listResults);
        CollectionAssert.AreEqual(new (object?, int)[] { ("x", 0), ("y", 1) }, iteratorResults);
    }

    [TestMethod]
    public async Task ForEachAsync_NonGeneric_WhenSourceOrActionIsNull_CompletesWithoutProcessing()
    {
        IEnumerable? nullSource = null;
        IEnumerable source = new ArrayList { 1 };

        await nullSource!.ForEachAsync(item =>
        {
            Assert.Fail("The action must not be invoked.");
            return Task.CompletedTask;
        });
        await nullSource!.ForEachAsync((item, index) =>
        {
            Assert.Fail("The action must not be invoked.");
            return Task.CompletedTask;
        });
        await source.ForEachAsync((Func<object?, Task>)null!);
        await source.ForEachAsync((Func<object?, int, Task>)null!);
    }

    [TestMethod]
    public async Task ForEachAsync_NonGeneric_WhenActionFaults_PropagatesException()
    {
        IEnumerable source = new ArrayList { 1, 2 };

        InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => source.ForEachAsync(item => Task.FromException(new InvalidOperationException($"failed:{item}"))));

        Assert.AreEqual("failed:1", exception.Message);
    }
}
