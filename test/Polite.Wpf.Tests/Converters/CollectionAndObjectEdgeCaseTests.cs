using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class CollectionCountConverterEdgeCaseTests
{
    [TestMethod]
    public void ConvertCountsLazyEnumerableExactlyOnce()
    {
        var enumerable = new CountingEnumerable(3);
        var converter = new CollectionCountConverter();

        object? result = ((IValueConverter)converter).Convert(
            enumerable,
            typeof(int),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(3, result);
        Assert.AreEqual(1, enumerable.EnumeratorCount);
    }

    [TestMethod]
    public void ConvertUsesICollectionCountWithoutEnumerating()
    {
        var collection = new CountingCollection(7);
        var converter = new CollectionCountConverter();

        object? result = ((IValueConverter)converter).Convert(
            collection,
            typeof(int),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(7, result);
    }

    [TestMethod]
    public void ConvertCountsCommonCollections()
    {
        IValueConverter converter = new CollectionCountConverter();

        Assert.AreEqual(3, converter.Convert(new HashSet<int> { 1, 2, 3 }, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(2, converter.Convert(new Queue<int>(new[] { 1, 2 }), typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(1, converter.Convert(new Stack<int>(new[] { 1 }), typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(0, converter.Convert(Array.Empty<int>(), typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(4, converter.Convert(new List<int> { 1, 2, 3, 4 }, typeof(int), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        IValueConverter converter = new CollectionCountConverter();

        object? result = converter.Convert(
            new[] { 1, 2 },
            typeof(string),
            "parameter",
            CultureInfo.GetCultureInfo("ja-JP"));

        Assert.AreEqual(2, result);
    }
}

[TestClass]
public sealed class ObjectConverterEdgeCaseTests
{
    [TestMethod]
    public void NullOrEmptyConverterShortCircuitsOnNonCollectionEnumerable()
    {
        var enumerable = new TrackingEnumerable { HasItems = true };
        IValueConverter converter = new NullOrEmptyConverter { True = true, False = false };

        object? result = converter.Convert(enumerable, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(false, result);
        Assert.AreEqual(1, enumerable.GetEnumeratorCount);
        Assert.AreEqual(1, enumerable.MoveNextCount);
    }

    [TestMethod]
    public void NotNullOrEmptyConverterShortCircuitsOnNonCollectionEnumerable()
    {
        var enumerable = new TrackingEnumerable { HasItems = true };
        IValueConverter converter = new NotNullOrEmptyConverter { True = true, False = false };

        object? result = converter.Convert(enumerable, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(true, result);
        Assert.AreEqual(1, enumerable.GetEnumeratorCount);
        Assert.AreEqual(1, enumerable.MoveNextCount);
    }

    [TestMethod]
    public void NullOrEmptyConverterHandlesEmptyNonCollectionEnumerable()
    {
        var enumerable = new TrackingEnumerable { HasItems = false };
        IValueConverter converter = new NullOrEmptyConverter { True = true, False = false };

        object? result = converter.Convert(enumerable, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(true, result);
        Assert.AreEqual(1, enumerable.GetEnumeratorCount);
        Assert.AreEqual(1, enumerable.MoveNextCount);
    }

    [TestMethod]
    public void NotNullOrEmptyConverterHandlesEmptyNonCollectionEnumerable()
    {
        var enumerable = new TrackingEnumerable { HasItems = false };
        IValueConverter converter = new NotNullOrEmptyConverter { True = true, False = false };

        object? result = converter.Convert(enumerable, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(false, result);
        Assert.AreEqual(1, enumerable.GetEnumeratorCount);
        Assert.AreEqual(1, enumerable.MoveNextCount);
    }

    [TestMethod]
    public void EmptyCollectionConvertersUseICollectionCountWithoutEnumerating()
    {
        IValueConverter isEmpty = new NullOrEmptyConverter { True = true, False = false };
        IValueConverter isNotEmpty = new NotNullOrEmptyConverter { True = true, False = false };

        Assert.AreEqual(false, isEmpty.Convert(new CountingCollection(7), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, isNotEmpty.Convert(new CountingCollection(7), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, isEmpty.Convert(new CountingCollection(0), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isNotEmpty.Convert(new CountingCollection(0), typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullConvertersReturnNullWhenTrueAndFalseAreNotConfigured()
    {
        IValueConverter isNull = new NullConverter();
        IValueConverter isNotNull = new NotNullConverter();

        Assert.IsNull(isNull.Convert(null, typeof(object), null, CultureInfo.InvariantCulture));
        Assert.IsNull(isNull.Convert("value", typeof(object), null, CultureInfo.InvariantCulture));
        Assert.IsNull(isNotNull.Convert(null, typeof(object), null, CultureInfo.InvariantCulture));
        Assert.IsNull(isNotNull.Convert("value", typeof(object), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullConvertersTreatValueTypesAndEmptyStringAsNotNull()
    {
        IValueConverter isNull = new NullConverter { True = true, False = false };
        IValueConverter isNotNull = new NotNullConverter { True = true, False = false };
        object[] nonNullValues = { 0, false, string.Empty, new object(), Guid.Empty };

        foreach (object value in nonNullValues)
        {
            Assert.AreEqual(false, isNull.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(true, isNotNull.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    [DataRow("\u00A0", true)]
    [DataRow("\u2003", true)]
    [DataRow("\u3000", true)]
    [DataRow(" \t\r\n", true)]
    [DataRow("\0", false)]
    [DataRow("a\u00A0", false)]
    public void WhiteSpaceConvertersClassifyUnicodeText(string value, bool expectedWhiteSpace)
    {
        IValueConverter isWhiteSpace = new NullOrWhiteSpaceConverter { True = true, False = false };
        IValueConverter isNotWhiteSpace = new NotNullOrWhiteSpaceConverter { True = true, False = false };

        Assert.AreEqual(expectedWhiteSpace, isWhiteSpace.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(!expectedWhiteSpace, isNotWhiteSpace.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void WhiteSpaceConvertersReturnNullWhenTrueAndFalseAreNotConfigured()
    {
        IValueConverter isWhiteSpace = new NullOrWhiteSpaceConverter();
        IValueConverter isNotWhiteSpace = new NotNullOrWhiteSpaceConverter();

        Assert.IsNull(isWhiteSpace.Convert(null, typeof(object), null, CultureInfo.InvariantCulture));
        Assert.IsNull(isWhiteSpace.Convert("   ", typeof(object), null, CultureInfo.InvariantCulture));
        Assert.IsNull(isNotWhiteSpace.Convert(null, typeof(object), null, CultureInfo.InvariantCulture));
        Assert.IsNull(isNotWhiteSpace.Convert("value", typeof(object), null, CultureInfo.InvariantCulture));
    }
}

internal sealed class CountingEnumerable : IEnumerable
{
    private readonly int count;

    public CountingEnumerable(int count)
    {
        this.count = count;
    }

    public int EnumeratorCount { get; private set; }

    public IEnumerator GetEnumerator()
    {
        EnumeratorCount++;
        return new CountingEnumerator(count);
    }

    private sealed class CountingEnumerator : IEnumerator
    {
        private readonly int count;
        private int index = -1;

        public CountingEnumerator(int count)
        {
            this.count = count;
        }

        public object Current => index;

        public bool MoveNext() => ++index < count;

        public void Reset() => index = -1;
    }
}

internal sealed class TrackingEnumerable : IEnumerable
{
    public bool HasItems { get; set; }

    public int GetEnumeratorCount { get; private set; }

    public int MoveNextCount { get; private set; }

    public IEnumerator GetEnumerator()
    {
        GetEnumeratorCount++;
        return new TrackingEnumerator(this);
    }

    private sealed class TrackingEnumerator : IEnumerator
    {
        private readonly TrackingEnumerable owner;
        private bool yielded;

        public TrackingEnumerator(TrackingEnumerable owner)
        {
            this.owner = owner;
        }

        public object Current => "item";

        public bool MoveNext()
        {
            owner.MoveNextCount++;
            if (!owner.HasItems || yielded)
            {
                return false;
            }

            yielded = true;
            return true;
        }

        public void Reset() => yielded = false;
    }
}

internal sealed class CountingCollection : ICollection
{
    public CountingCollection(int count)
    {
        Count = count;
    }

    public int Count { get; }

    public bool IsSynchronized => false;

    public object SyncRoot => this;

    public void CopyTo(Array array, int index) => throw new NotSupportedException();

    public IEnumerator GetEnumerator() => throw new InvalidOperationException("Collection must not be enumerated.");
}
