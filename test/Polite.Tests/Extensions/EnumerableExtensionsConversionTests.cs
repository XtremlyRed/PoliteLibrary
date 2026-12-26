using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Linq;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for conversion, collection mutation, and read-only wrapper helpers in <see cref="EnumerableExtensions"/>.
/// </summary>
[TestClass]
public sealed class EnumerableExtensionsConversionTests
{
    [TestMethod]
    public void ToReadOnlyCollection_WhenAlreadyReadOnlyCollection_ReturnsSameInstance()
    {
        ReadOnlyCollection<int> source = new(new List<int> { 1, 2, 3 });

        ReadOnlyCollection<int> result = source.ToReadOnlyCollection();

        Assert.AreSame(source, result);
    }

    [TestMethod]
    public void ToReadOnlyCollection_OnList_WrapsLiveListWithoutCopying()
    {
        List<int> list = [1, 2];

        ReadOnlyCollection<int> result = list.ToReadOnlyCollection();
        list.Add(3);

        Assert.AreEqual(3, result.Count);
        Assert.AreEqual(3, result[2]);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<int>)result).Add(4));
    }

    [TestMethod]
    public void ToReadOnlyCollection_OnArray_WrapsLiveArray()
    {
        int[] array = [1, 2];

        ReadOnlyCollection<int> result = array.ToReadOnlyCollection();
        array[0] = 9;

        Assert.AreEqual(9, result[0]);
    }

    [TestMethod]
    public void ToReadOnlyCollection_OnIterator_CopiesElements()
    {
        IEnumerable<int> source = EnumerableTestData.Enumerate(1, 2, 3);

        ReadOnlyCollection<int> result = source.ToReadOnlyCollection();

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.ToArray());
    }

    [TestMethod]
    public void ToReadOnlyCollection_WhenSourceIsNull_ThrowsArgumentNullException()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.ToReadOnlyCollection<int>(null!));

        Assert.AreEqual("source", exception.ParamName);
    }

    [TestMethod]
    public void ToReadOnlyDictionary_ProjectsAndMaterializesPairs()
    {
        (int Id, string Name)[] source = [(1, "a"), (2, "b")];

        ReadOnlyDictionary<int, string> result = source.ToReadOnlyDictionary(item => item.Id, item => item.Name);

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("a", result[1]);
        Assert.AreEqual("b", result[2]);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<int, string>)result).Add(3, "c"));
    }

    [TestMethod]
    public void ToReadOnlyDictionary_WhenKeysAreDuplicated_ThrowsArgumentException()
    {
        KeyValuePair<int, string>[] source =
        [
            new(1, "a"),
            new(1, "b"),
        ];

        Assert.ThrowsExactly<ArgumentException>(() => source.ToReadOnlyDictionary(item => item.Key, item => item.Value));
    }

    [TestMethod]
    public void ToReadOnlyDictionary_WhenSourceIsNull_ThrowsArgumentNullException()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.ToReadOnlyDictionary<int, int, int>(null!, item => item, item => item));

        Assert.AreEqual("source", exception.ParamName);
    }

    [TestMethod]
    public void ToReadOnlayDictionary_WhenSourceIsReadOnlyDictionary_ReturnsSameInstance()
    {
        ReadOnlyDictionary<int, string> source = new(new Dictionary<int, string> { [1] = "a" });

        IReadOnlyDictionary<int, string> result = source.ToReadOnlayDictionary();

        Assert.AreSame(source, result);
    }

    [TestMethod]
    public void ToReadOnlayDictionary_WhenSourceIsDictionary_ReturnsSameInstance()
    {
        Dictionary<int, string> source = new() { [1] = "a" };

        IReadOnlyDictionary<int, string> result = source.ToReadOnlayDictionary();

        Assert.AreSame(source, result);
    }

    [TestMethod]
    public void ToReadOnlayDictionary_WhenSourceIsMutableDictionaryOnly_WrapsLiveDictionary()
    {
        DictionaryOnly<int, string> source = new() { [1] = "a" };

        IReadOnlyDictionary<int, string> result = source.ToReadOnlayDictionary();
        source[2] = "b";

        Assert.IsInstanceOfType<ReadOnlyDictionary<int, string>>(result);
        Assert.AreEqual("a", result[1]);
        Assert.AreEqual("b", result[2]);
    }

    [TestMethod]
    public void ToReadOnlayDictionary_WhenSourceIsPairSequence_MaterializesDictionary()
    {
        IEnumerable<KeyValuePair<int, string>> source = EnumerableTestData.Enumerate(
            new KeyValuePair<int, string>(1, "a"),
            new KeyValuePair<int, string>(2, "b"));

        IReadOnlyDictionary<int, string> result = source.ToReadOnlayDictionary();

        Assert.IsInstanceOfType<ReadOnlyDictionary<int, string>>(result);
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("b", result[2]);
    }

    [TestMethod]
    public void ToReadOnlayDictionary_WhenPairSequenceHasDuplicates_ThrowsArgumentException()
    {
        KeyValuePair<int, string>[] source =
        [
            new(1, "a"),
            new(1, "b"),
        ];

        Assert.ThrowsExactly<ArgumentException>(() => source.ToReadOnlayDictionary());
    }

    [TestMethod]
    public void ToReadOnlayDictionary_WhenSourceIsNull_ThrowsArgumentNullException()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.ToReadOnlayDictionary<int, string>(null!));

        Assert.AreEqual("dict", exception.ParamName);
    }

    [TestMethod]
    public void Clear_DrainsProducerConsumerCollectionsAndIgnoresNullAndEmpty()
    {
        ConcurrentQueue<int> queue = new();
        queue.Enqueue(1);
        queue.Enqueue(2);
        ConcurrentBag<int> bag = new();
        bag.Add(10);
        bag.Add(20);

        queue.Clear();
        bag.Clear();

        Assert.AreEqual(0, queue.Count);
        Assert.AreEqual(0, bag.Count);

        ConcurrentQueue<int> empty = new();
        empty.Clear();
        Assert.AreEqual(0, empty.Count);

        IProducerConsumerCollection<int>? nullCollection = null;
        nullCollection!.Clear();
    }

    [TestMethod]
    public void AddRange_Params_AppendsElementsAndIgnoresNullAndEmpty()
    {
        Collection<int> collection = new() { 1 };

        collection.AddRange(2, 3);
        collection.AddRange();
        collection.AddRange((int[])null!);

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, collection.ToList());
    }

    [TestMethod]
    public void AddRange_Enumerable_AppendsElementsAndIgnoresNull()
    {
        Collection<int> collection = new() { 1 };

        collection.AddRange(new List<int> { 2, 3 });
        collection.AddRange((IEnumerable<int>)null!);

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, collection.ToList());
    }

    [TestMethod]
    public void AddRange_WhenCollectionIsNull_DoesNothing()
    {
        Collection<int>? nullCollection = null;

        nullCollection!.AddRange(1, 2);
        nullCollection!.AddRange(new List<int> { 3, 4 });
    }

    [TestMethod]
    public void ToReadOnlyList_OnList_WrapsLiveListWithoutCopying()
    {
        List<int> list = [1, 2];

        IReadOnlyList<int> result = list.ToReadOnlyList();
        list.Add(3);

        Assert.AreEqual(3, result.Count);
        Assert.AreEqual(3, result[2]);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<int>)result).Add(4));
    }

    [TestMethod]
    public void ToReadOnlyList_OnArray_WrapsLiveArray()
    {
        int[] array = [1, 2];

        IReadOnlyList<int> result = array.ToReadOnlyList();
        array[0] = 9;

        Assert.AreEqual(9, result[0]);
    }

    [TestMethod]
    public void ToReadOnlyList_OnIterator_CopiesElements()
    {
        IEnumerable<int> source = EnumerableTestData.Enumerate(1, 2, 3);

        IReadOnlyList<int> result = source.ToReadOnlyList();

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.ToArray());
    }

    [TestMethod]
    public void ToReadOnlyList_WhenSourceIsNull_ThrowsArgumentNullException()
    {
        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.ToReadOnlyList<int>(null!));

        Assert.AreEqual("source", exception.ParamName);
    }
}
