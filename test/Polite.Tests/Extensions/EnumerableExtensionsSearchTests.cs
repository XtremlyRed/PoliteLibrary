using System.Linq;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for filtering and indexed search helpers in <see cref="EnumerableExtensions"/>.
/// </summary>
[TestClass]
public sealed class EnumerableExtensionsSearchTests
{
    [TestMethod]
    public void WhereIf_WhenConditionIsTrue_FiltersElements()
    {
        int[] source = [1, 2, 3, 4, 5];

        IEnumerable<int> result = source.WhereIf(true, item => item % 2 == 0);

        CollectionAssert.AreEqual(new[] { 2, 4 }, result.ToArray());
    }

    [TestMethod]
    public void WhereIf_WhenConditionIsFalse_ReturnsSameSourceReference()
    {
        IEnumerable<int> source = new List<int> { 1, 2, 3 };

        IEnumerable<int> result = source.WhereIf(false, item => item > 1);

        Assert.AreSame(source, result);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.ToArray());
    }

    [TestMethod]
    public void WhereIf_WhenArgumentsAreNull_ThrowsArgumentNullException()
    {
        int[] source = [1, 2, 3];

        ArgumentNullException sourceException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.WhereIf((IEnumerable<int>)null!, true, item => true));
        ArgumentNullException filterException = Assert.ThrowsExactly<ArgumentNullException>(
            () => source.WhereIf(true, (Func<int, bool>)null!));

        Assert.AreEqual("source", sourceException.ParamName);
        Assert.AreEqual("filter", filterException.ParamName);
    }

    [TestMethod]
    public void IndexOf_FindsFirstMatchInListReadOnlyListAndIterator()
    {
        int[] array = [10, 20, 30, 20];
        ReadOnlyListOnly<int> readOnly = new(10, 20, 30, 20);
        IEnumerable<int> iterator = EnumerableTestData.Enumerate(10, 20, 30, 20);

        Assert.AreEqual(1, array.IndexOf(item => item == 20));
        Assert.AreEqual(1, readOnly.IndexOf(item => item == 20));
        Assert.AreEqual(1, iterator.IndexOf(item => item == 20));
    }

    [TestMethod]
    public void IndexOf_WhenNoMatch_ReturnsMinusOne()
    {
        Assert.AreEqual(-1, Array.Empty<int>().IndexOf(item => item == 1));
        Assert.AreEqual(-1, EnumerableTestData.Enumerate(1, 2).IndexOf(item => item == 3));
    }

    [TestMethod]
    public void IndexOf_WhenArgumentsAreNull_ThrowsArgumentNullException()
    {
        int[] source = [1];

        ArgumentNullException sourceException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.IndexOf((IEnumerable<int>)null!, item => true));
        ArgumentNullException filterException = Assert.ThrowsExactly<ArgumentNullException>(
            () => source.IndexOf((Func<int, bool>)null!));

        Assert.AreEqual("source", sourceException.ParamName);
        Assert.AreEqual("filter", filterException.ParamName);
    }

    [TestMethod]
    public void TryIndexOf_WhenMatchExists_ReturnsTrueAndIndex()
    {
        int[] array = [10, 20, 30];
        ReadOnlyListOnly<int> readOnly = new(10, 20, 30);
        IEnumerable<int> iterator = EnumerableTestData.Enumerate(10, 20, 30);

        Assert.IsTrue(array.TryIndexOf(item => item == 30, out int arrayIndex));
        Assert.IsTrue(readOnly.TryIndexOf(item => item == 20, out int readOnlyIndex));
        Assert.IsTrue(iterator.TryIndexOf(item => item == 10, out int iteratorIndex));
        Assert.AreEqual(2, arrayIndex);
        Assert.AreEqual(1, readOnlyIndex);
        Assert.AreEqual(0, iteratorIndex);
    }

    [TestMethod]
    public void TryIndexOf_WhenNoMatchExists_ReturnsFalseAndMinusOne()
    {
        int[] array = [10, 20];
        ReadOnlyListOnly<int> readOnly = new(10, 20);

        Assert.IsFalse(array.TryIndexOf(item => item == 99, out int arrayIndex));
        Assert.IsFalse(readOnly.TryIndexOf(item => item == 99, out int readOnlyIndex));
        Assert.IsFalse(EnumerableTestData.Enumerate(10, 20).TryIndexOf(item => item == 99, out int iteratorIndex));
        Assert.AreEqual(-1, arrayIndex);
        Assert.AreEqual(-1, readOnlyIndex);
        Assert.AreEqual(-1, iteratorIndex);
    }

    [TestMethod]
    public void TryIndexOf_WhenArgumentsAreNull_ThrowsArgumentNullException()
    {
        int[] source = [1];

        ArgumentNullException sourceException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.TryIndexOf((IEnumerable<int>)null!, item => true, out _));
        ArgumentNullException filterException = Assert.ThrowsExactly<ArgumentNullException>(
            () => source.TryIndexOf((Func<int, bool>)null!, out _));

        Assert.AreEqual("source", sourceException.ParamName);
        Assert.AreEqual("filter", filterException.ParamName);
    }

    [TestMethod]
    public void IndexOfMany_ReturnsAllMatchingIndicesForListReadOnlyListAndIterator()
    {
        int[] array = [1, 2, 3, 2, 4, 2];
        ReadOnlyListOnly<int> readOnly = new(1, 2, 3, 2, 4, 2);
        IEnumerable<int> iterator = EnumerableTestData.Enumerate(1, 2, 3, 2, 4, 2);

        CollectionAssert.AreEqual(new[] { 1, 3, 5 }, array.IndexOfMany(item => item == 2).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 3, 5 }, readOnly.IndexOfMany(item => item == 2).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 3, 5 }, iterator.IndexOfMany(item => item == 2).ToArray());
    }

    [TestMethod]
    public void IndexOfMany_WhenNoMatch_ReturnsEmptySequence()
    {
        CollectionAssert.AreEqual(Array.Empty<int>(), new[] { 1, 2 }.IndexOfMany(item => item == 9).ToArray());
    }

    [TestMethod]
    public void IndexOfMany_DefersNullValidationUntilEnumeration()
    {
        IEnumerable<int> nullSourceSequence = EnumerableExtensions.IndexOfMany<int>(null!, item => true);
        IEnumerable<int> nullFilterSequence = new[] { 1 }.IndexOfMany(null!);

        ArgumentNullException sourceException = Assert.ThrowsExactly<ArgumentNullException>(() => nullSourceSequence.ToArray());
        ArgumentNullException filterException = Assert.ThrowsExactly<ArgumentNullException>(() => nullFilterSequence.ToArray());

        Assert.AreEqual("source", sourceException.ParamName);
        Assert.AreEqual("filter", filterException.ParamName);
    }
}
