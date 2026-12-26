using System.Linq;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for pagination, joining, and end-relative indexing helpers in <see cref="EnumerableExtensions"/>.
/// </summary>
[TestClass]
public sealed class EnumerableExtensionsPagingAndJoinTests
{
    [TestMethod]
    public void Paginate_ReturnsRequestedOneBasedPage()
    {
        int[] source = [1, 2, 3, 4, 5];

        CollectionAssert.AreEqual(new[] { 1, 2 }, source.Paginate(1, 2).ToArray());
        CollectionAssert.AreEqual(new[] { 3, 4 }, source.Paginate(2, 2).ToArray());
        CollectionAssert.AreEqual(new[] { 5 }, source.Paginate(3, 2).ToArray());
        CollectionAssert.AreEqual(Array.Empty<int>(), source.Paginate(4, 2).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, source.Paginate(1, 10).ToArray());
        CollectionAssert.AreEqual(Array.Empty<int>(), source.Paginate(2, 0).ToArray());
    }

    [TestMethod]
    public void Paginate_IsDeferredAndNullSourceThrowsImmediately()
    {
        int enumerated = 0;
        IEnumerable<int> Source()
        {
            enumerated++;
            yield return 1;
        }

        IEnumerable<int> page = Source().Paginate(1, 1);

        Assert.AreEqual(0, enumerated);
        CollectionAssert.AreEqual(new[] { 1 }, page.ToArray());
        Assert.AreEqual(1, enumerated);

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.Paginate((IEnumerable<int>)null!, 1, 1));
        Assert.AreEqual("source", exception.ParamName);
    }

    [TestMethod]
    public void Paginate_DoesNotValidatePageIndexOrPageSize()
    {
        int[] source = [1, 2, 3];

        CollectionAssert.AreEqual(new[] { 1, 2 }, source.Paginate(0, 2).ToArray());
        CollectionAssert.AreEqual(Array.Empty<int>(), source.Paginate(1, -1).ToArray());
    }

    [TestMethod]
    public void Join_WithDefaultAndCustomSeparators_ConcatenatesElements()
    {
        int[] source = [1, 2, 3];

        Assert.AreEqual("1,2,3", source.Join());
        Assert.AreEqual("1-2-3", source.Join("-"));
        Assert.AreEqual(string.Empty, Array.Empty<int>().Join("-"));
    }

    [TestMethod]
    public void Join_WithSelector_ProjectsAndConcatenatesElements()
    {
        int[] source = [1, 2, 3];

        Assert.AreEqual("1,2,3", source.Join(item => item.ToString()));
        Assert.AreEqual("01|02|03", source.Join(item => item.ToString("00"), "|"));
    }

    [TestMethod]
    public void Join_WhenArgumentsAreNull_ThrowsArgumentNullException()
    {
        int[] source = [1];

        ArgumentNullException sourceException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.Join((IEnumerable<int>)null!));
        ArgumentNullException separatorException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.Join(source, (string)null!));
        ArgumentNullException selectorException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.Join(source, (Func<int, string>)null!));
        ArgumentNullException selectorSeparatorException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.Join(source, item => item.ToString(), null!));

        Assert.AreEqual("source", sourceException.ParamName);
        Assert.AreEqual("intervalSymbol", separatorException.ParamName);
        Assert.AreEqual("selector", selectorException.ParamName);
        Assert.AreEqual("intervalSymbol", selectorSeparatorException.ParamName);
    }

    [TestMethod]
    public void At_OnIList_SupportsZeroBasedAndNegativeIndexes()
    {
        IList<int> list = new List<int> { 10, 20, 30 };

        Assert.AreEqual(10, list.At(0));
        Assert.AreEqual(30, list.At(2));
        Assert.AreEqual(30, list.At(-1));
        Assert.AreEqual(20, list.At(-2));
        Assert.AreEqual(10, list.At(-3));
    }

    [TestMethod]
    public void At_OnIReadOnlyList_SupportsZeroBasedAndNegativeIndexes()
    {
        IReadOnlyList<int> list = new ReadOnlyListOnly<int>(10, 20, 30);

        Assert.AreEqual(10, list.At(0));
        Assert.AreEqual(30, list.At(2));
        Assert.AreEqual(30, list.At(-1));
        Assert.AreEqual(20, list.At(-2));
        Assert.AreEqual(10, list.At(-3));
    }

    [TestMethod]
    public void At_OnArray_SupportsZeroBasedAndNegativeIndexes()
    {
        int[] array = [10, 20, 30];

        Assert.AreEqual(10, array.At(0));
        Assert.AreEqual(30, array.At(2));
        Assert.AreEqual(30, array.At(-1));
        Assert.AreEqual(20, array.At(-2));
        Assert.AreEqual(10, array.At(-3));
    }

    [TestMethod]
    public void At_WhenIndexIsOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        IList<int> list = new List<int> { 10, 20 };
        IReadOnlyList<int> readOnly = new ReadOnlyListOnly<int>(10, 20);
        int[] array = [10, 20];

        ArgumentOutOfRangeException listPositive = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => list.At(2));
        ArgumentOutOfRangeException listNegative = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => list.At(-3));
        ArgumentOutOfRangeException readOnlyPositive = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => readOnly.At(2));
        ArgumentOutOfRangeException readOnlyNegative = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => readOnly.At(-3));
        ArgumentOutOfRangeException arrayPositive = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => array.At(2));
        ArgumentOutOfRangeException arrayNegative = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => array.At(-3));

        Assert.AreEqual("index", listPositive.ParamName);
        Assert.AreEqual("index", listNegative.ParamName);
        Assert.AreEqual("index", readOnlyPositive.ParamName);
        Assert.AreEqual("index", readOnlyNegative.ParamName);
        Assert.AreEqual("index", arrayPositive.ParamName);
        Assert.AreEqual("index", arrayNegative.ParamName);
    }

    [TestMethod]
    public void At_OnEmptySequence_ThrowsArgumentOutOfRangeException()
    {
        IList<int> list = new List<int>();
        IReadOnlyList<int> readOnly = new ReadOnlyListOnly<int>();
        int[] array = [];

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => list.At(0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => readOnly.At(0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => array.At(0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => list.At(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => readOnly.At(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => array.At(-1));
    }

    [TestMethod]
    public void At_WhenSourceIsNull_ThrowsArgumentNullException()
    {
        ArgumentNullException listException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.At((IList<int>)null!, 0));
        ArgumentNullException readOnlyException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.At((IReadOnlyList<int>)null!, 0));
        ArgumentNullException arrayException = Assert.ThrowsExactly<ArgumentNullException>(
            () => EnumerableExtensions.At((int[])null!, 0));

        Assert.AreEqual("sources", listException.ParamName);
        Assert.AreEqual("sources", readOnlyException.ParamName);
        Assert.AreEqual("sources", arrayException.ParamName);
    }
}
