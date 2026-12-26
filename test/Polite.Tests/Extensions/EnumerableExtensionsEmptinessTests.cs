using System.Collections;
using System.Collections.ObjectModel;

namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the emptiness checks in <see cref="EnumerableExtensions"/>.
/// </summary>
[TestClass]
public sealed class EnumerableExtensionsEmptinessTests
{
    [TestMethod]
    public void IsNullOrEmpty_NonGeneric_HandlesNullArrayCollectionAndIterator()
    {
        Assert.IsTrue(((IEnumerable?)null).IsNullOrEmpty());
        Assert.IsTrue(Array.Empty<int>().IsNullOrEmpty());
        Assert.IsFalse(new[] { 1 }.IsNullOrEmpty());
        Assert.IsTrue(new ArrayList().IsNullOrEmpty());
        Assert.IsFalse(new ArrayList { "a" }.IsNullOrEmpty());
        Assert.IsTrue(EnumerableTestData.Enumerate<int>().IsNullOrEmpty());
        Assert.IsFalse(EnumerableTestData.Enumerate(1).IsNullOrEmpty());
    }

    [TestMethod]
    public void IsNotNullOrEmpty_NonGeneric_HandlesNullArrayCollectionAndIterator()
    {
        Assert.IsFalse(((IEnumerable?)null).IsNotNullOrEmpty());
        Assert.IsFalse(Array.Empty<int>().IsNotNullOrEmpty());
        Assert.IsTrue(new[] { 1 }.IsNotNullOrEmpty());
        Assert.IsFalse(new ArrayList().IsNotNullOrEmpty());
        Assert.IsTrue(new ArrayList { "a" }.IsNotNullOrEmpty());
        Assert.IsFalse(EnumerableTestData.Enumerate<int>().IsNotNullOrEmpty());
        Assert.IsTrue(EnumerableTestData.Enumerate(1).IsNotNullOrEmpty());
    }

    [TestMethod]
    public void IsNullOrEmpty_Generic_HandlesNullListReadOnlyCollectionAndIterator()
    {
        Assert.IsTrue(((IEnumerable<int>?)null).IsNullOrEmpty());
        Assert.IsTrue(new List<int>().IsNullOrEmpty());
        Assert.IsFalse(new List<int> { 1 }.IsNullOrEmpty());
        Assert.IsTrue(new ReadOnlyCollection<int>(Array.Empty<int>()).IsNullOrEmpty());
        Assert.IsFalse(new ReadOnlyCollection<int>(new[] { 1 }).IsNullOrEmpty());
        Assert.IsTrue(new ReadOnlyListOnly<int>().IsNullOrEmpty());
        Assert.IsFalse(new ReadOnlyListOnly<int>(1).IsNullOrEmpty());
        Assert.IsTrue(EnumerableTestData.Enumerate<int>().IsNullOrEmpty());
        Assert.IsFalse(EnumerableTestData.Enumerate(1).IsNullOrEmpty());
    }

    [TestMethod]
    public void IsNotNullOrEmpty_Generic_HandlesNullListReadOnlyCollectionAndIterator()
    {
        Assert.IsFalse(((IEnumerable<int>?)null).IsNotNullOrEmpty());
        Assert.IsFalse(new List<int>().IsNotNullOrEmpty());
        Assert.IsTrue(new List<int> { 1 }.IsNotNullOrEmpty());
        Assert.IsFalse(new ReadOnlyCollection<int>(Array.Empty<int>()).IsNotNullOrEmpty());
        Assert.IsTrue(new ReadOnlyCollection<int>(new[] { 1 }).IsNotNullOrEmpty());
        Assert.IsFalse(new ReadOnlyListOnly<int>().IsNotNullOrEmpty());
        Assert.IsTrue(new ReadOnlyListOnly<int>(1).IsNotNullOrEmpty());
        Assert.IsFalse(EnumerableTestData.Enumerate<int>().IsNotNullOrEmpty());
        Assert.IsTrue(EnumerableTestData.Enumerate(1).IsNotNullOrEmpty());
    }

    [TestMethod]
    public void EmptinessChecks_AreMutuallyExclusive()
    {
        IEnumerable<int>?[] sources =
        [
            null,
            Array.Empty<int>(),
            new List<int>(),
            new List<int> { 1 },
            new ReadOnlyListOnly<int>(),
            new ReadOnlyListOnly<int>(1),
            EnumerableTestData.Enumerate<int>(),
            EnumerableTestData.Enumerate(1),
        ];

        foreach (IEnumerable<int>? source in sources)
        {
            Assert.AreNotEqual(source.IsNullOrEmpty(), source.IsNotNullOrEmpty());
        }
    }
}
