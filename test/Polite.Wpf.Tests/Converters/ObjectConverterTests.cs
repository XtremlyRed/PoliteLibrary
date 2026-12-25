using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class CollectionCountConverterTests
{
    [TestMethod]
    public void ConvertReturnsCountForArray()
    {
        var converter = new CollectionCountConverter();

        object? result = ((IValueConverter)converter).Convert(
            new[] { 1, 2, 3 },
            typeof(int),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(3, result);
    }

    [TestMethod]
    public void ConvertReturnsCountForList()
    {
        var converter = new CollectionCountConverter();
        var items = new List<string> { "a", "b" };

        object? result = ((IValueConverter)converter).Convert(items, typeof(int), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(2, result);
    }

    [TestMethod]
    public void ConvertReturnsCountForNonCollectionEnumerable()
    {
        var converter = new CollectionCountConverter();

        object? result = ((IValueConverter)converter).Convert(
            EnumerateItems(),
            typeof(int),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(4, result);
    }

    [TestMethod]
    public void ConvertReturnsZeroForNullInput()
    {
        var converter = new CollectionCountConverter();

        object? result = ((IValueConverter)converter).Convert(null, typeof(int), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(0, result);
    }

    [TestMethod]
    public void ConvertReturnsZeroForEmptyCollection()
    {
        var converter = new CollectionCountConverter();

        object? result = ((IValueConverter)converter).Convert(
            Array.Empty<int>(),
            typeof(int),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(0, result);
    }

    [TestMethod]
    public void ConvertCountsStringCharacters()
    {
        var converter = new CollectionCountConverter();

        object? result = ((IValueConverter)converter).Convert("abc", typeof(int), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(3, result);
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionForWrongInputType()
    {
        var converter = new CollectionCountConverter();

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert(42, typeof(int), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, "current value type is not System.Collections.IEnumerable");
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        var converter = new CollectionCountConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack(3, typeof(IEnumerable), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new CollectionCountConverter();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    private static IEnumerable EnumerateItems()
    {
        yield return 1;
        yield return 2;
        yield return 3;
        yield return 4;
    }
}

[TestClass]
public sealed class NullConverterTests
{
    [TestMethod]
    public void NullConverterReturnsTrueForNull()
    {
        var converter = new NullConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(null, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(true, result);
    }

    [TestMethod]
    public void NullConverterReturnsFalseForNonNull()
    {
        var converter = new NullConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert("value", typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(false, result);
    }

    [TestMethod]
    public void NullConverterUsesConfiguredTrueAndFalseValues()
    {
        var converter = new NullConverter { True = "is null", False = "not null" };
        IValueConverter valueConverter = converter;

        Assert.AreEqual("is null", valueConverter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("not null", valueConverter.Convert(0, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NotNullConverterReturnsTrueForNonNull()
    {
        var converter = new NotNullConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert("value", typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(true, result);
    }

    [TestMethod]
    public void NotNullConverterReturnsFalseForNull()
    {
        var converter = new NotNullConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(null, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(false, result);
    }

    [TestMethod]
    public void NotNullConverterUsesConfiguredTrueAndFalseValues()
    {
        var converter = new NotNullConverter { True = "not null", False = "is null" };
        IValueConverter valueConverter = converter;

        Assert.AreEqual("not null", valueConverter.Convert(0, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("is null", valueConverter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullConvertersIgnoreTargetTypeParameterAndCulture()
    {
        var nullConverter = new NullConverter { True = true, False = false };
        var notNullConverter = new NotNullConverter { True = true, False = false };
        var culture = CultureInfo.GetCultureInfo("es-ES");

        Assert.AreEqual(
            true,
            ((IValueConverter)nullConverter).Convert(null, typeof(string), new object(), culture));
        Assert.AreEqual(
            true,
            ((IValueConverter)notNullConverter).Convert(1, typeof(string), new object(), culture));
    }

    [TestMethod]
    public void NullConvertersConvertBackThrowsNotSupportedException()
    {
        var nullConverter = new NullConverter();
        var notNullConverter = new NotNullConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)nullConverter).ConvertBack(true, typeof(object), null, CultureInfo.InvariantCulture));
        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)notNullConverter).ConvertBack(true, typeof(object), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullConvertersProvideValueReturnTheSameInstance()
    {
        var nullConverter = new NullConverter();
        var notNullConverter = new NotNullConverter();

        Assert.AreSame(nullConverter, nullConverter.ProvideValue(new EmptyServiceProvider()));
        Assert.AreSame(notNullConverter, notNullConverter.ProvideValue(new EmptyServiceProvider()));
    }
}

[TestClass]
public sealed class EmptyCollectionConverterTests
{
    [TestMethod]
    public void NullOrEmptyConverterReturnsTrueForNull()
    {
        var converter = new NullOrEmptyConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(null, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(true, result);
    }

    [TestMethod]
    public void NullOrEmptyConverterReturnsTrueForEmptyCollection()
    {
        var converter = new NullOrEmptyConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(
            Array.Empty<int>(),
            typeof(bool),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(true, result);
    }

    [TestMethod]
    public void NullOrEmptyConverterReturnsFalseForNonEmptyCollection()
    {
        var converter = new NullOrEmptyConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(
            new[] { 1 },
            typeof(bool),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(false, result);
    }

    [TestMethod]
    public void NullOrEmptyConverterHandlesNonCollectionEnumerable()
    {
        var converter = new NullOrEmptyConverter { True = "empty", False = "not empty" };
        IValueConverter valueConverter = converter;

        Assert.AreEqual(
            "empty",
            valueConverter.Convert(EnumerateItems(0), typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "not empty",
            valueConverter.Convert(EnumerateItems(2), typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullOrEmptyConverterThrowsArgumentExceptionForWrongInputType()
    {
        var converter = new NullOrEmptyConverter();

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert(42, typeof(bool), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, "current value type is not System.Collections.IEnumerable");
    }

    [TestMethod]
    public void NotNullOrEmptyConverterReturnsFalseForNull()
    {
        var converter = new NotNullOrEmptyConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(null, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(false, result);
    }

    [TestMethod]
    public void NotNullOrEmptyConverterReturnsFalseForEmptyCollection()
    {
        var converter = new NotNullOrEmptyConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(
            Array.Empty<int>(),
            typeof(bool),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(false, result);
    }

    [TestMethod]
    public void NotNullOrEmptyConverterReturnsTrueForNonEmptyCollection()
    {
        var converter = new NotNullOrEmptyConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(
            new[] { 1 },
            typeof(bool),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual(true, result);
    }

    [TestMethod]
    public void NotNullOrEmptyConverterHandlesNonCollectionEnumerable()
    {
        var converter = new NotNullOrEmptyConverter { True = "not empty", False = "empty" };
        IValueConverter valueConverter = converter;

        Assert.AreEqual(
            "empty",
            valueConverter.Convert(EnumerateItems(0), typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "not empty",
            valueConverter.Convert(EnumerateItems(2), typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NotNullOrEmptyConverterThrowsArgumentExceptionForWrongInputType()
    {
        var converter = new NotNullOrEmptyConverter();

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert(42, typeof(bool), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, "current value type is not System.Collections.IEnumerable");
    }

    [TestMethod]
    public void EmptyCollectionConvertersConvertBackThrowNotSupportedException()
    {
        var nullOrEmpty = new NullOrEmptyConverter();
        var notNullOrEmpty = new NotNullOrEmptyConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)nullOrEmpty).ConvertBack(true, typeof(IEnumerable), null, CultureInfo.InvariantCulture));
        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)notNullOrEmpty).ConvertBack(true, typeof(IEnumerable), null, CultureInfo.InvariantCulture));
    }

    private static IEnumerable EnumerateItems(int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return i;
        }
    }
}

[TestClass]
public sealed class WhiteSpaceConverterTests
{
    [DataTestMethod]
    [DataRow(null, true)]
    [DataRow("", true)]
    [DataRow("   ", true)]
    [DataRow("\t\r\n", true)]
    [DataRow("a", false)]
    [DataRow(" a ", false)]
    public void NullOrWhiteSpaceConverterEvaluatesString(string? value, bool expected)
    {
        var converter = new NullOrWhiteSpaceConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(expected, result);
    }

    [DataTestMethod]
    [DataRow(null, false)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    [DataRow("\t\r\n", false)]
    [DataRow("a", true)]
    [DataRow(" a ", true)]
    public void NotNullOrWhiteSpaceConverterEvaluatesString(string? value, bool expected)
    {
        var converter = new NotNullOrWhiteSpaceConverter { True = true, False = false };

        object? result = ((IValueConverter)converter).Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void WhiteSpaceConvertersUseConfiguredTrueAndFalseValues()
    {
        var nullOrWhiteSpace = new NullOrWhiteSpaceConverter { True = "blank", False = "text" };
        var notNullWhiteSpace = new NotNullOrWhiteSpaceConverter { True = "text", False = "blank" };

        Assert.AreEqual(
            "blank",
            ((IValueConverter)nullOrWhiteSpace).Convert(" ", typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "text",
            ((IValueConverter)nullOrWhiteSpace).Convert("value", typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "text",
            ((IValueConverter)notNullWhiteSpace).Convert("value", typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "blank",
            ((IValueConverter)notNullWhiteSpace).Convert(" ", typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void WhiteSpaceConvertersThrowArgumentExceptionForWrongInputType()
    {
        var nullOrWhiteSpace = new NullOrWhiteSpaceConverter();
        var notNullWhiteSpace = new NotNullOrWhiteSpaceConverter();

        ArgumentException first = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)nullOrWhiteSpace).Convert(42, typeof(bool), null, CultureInfo.InvariantCulture));
        ArgumentException second = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)notNullWhiteSpace).Convert(42, typeof(bool), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(first.Message, "current value type is not System.String");
        StringAssert.Contains(second.Message, "current value type is not System.String");
    }

    [TestMethod]
    public void WhiteSpaceConvertersConvertBackThrowNotSupportedException()
    {
        var nullOrWhiteSpace = new NullOrWhiteSpaceConverter();
        var notNullWhiteSpace = new NotNullOrWhiteSpaceConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)nullOrWhiteSpace).ConvertBack(true, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)notNullWhiteSpace).ConvertBack(true, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void WhiteSpaceConvertersProvideValueReturnTheSameInstance()
    {
        var nullOrWhiteSpace = new NullOrWhiteSpaceConverter();
        var notNullWhiteSpace = new NotNullOrWhiteSpaceConverter();

        Assert.AreSame(nullOrWhiteSpace, nullOrWhiteSpace.ProvideValue(new EmptyServiceProvider()));
        Assert.AreSame(notNullWhiteSpace, notNullWhiteSpace.ProvideValue(new EmptyServiceProvider()));
    }
}
