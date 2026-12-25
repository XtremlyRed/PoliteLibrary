using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class CompareConverterTests
{
    [DataTestMethod]
    [DataRow(CompareMode.Equal, 5, 5, true)]
    [DataRow(CompareMode.Equal, 5, 6, false)]
    [DataRow(CompareMode.NotEqual, 5, 6, true)]
    [DataRow(CompareMode.NotEqual, 5, 5, false)]
    [DataRow(CompareMode.GreaterThan, 6, 5, true)]
    [DataRow(CompareMode.GreaterThan, 5, 5, false)]
    [DataRow(CompareMode.GreaterThan, 4, 5, false)]
    [DataRow(CompareMode.GreaterThanOrEqual, 5, 5, true)]
    [DataRow(CompareMode.GreaterThanOrEqual, 6, 5, true)]
    [DataRow(CompareMode.GreaterThanOrEqual, 4, 5, false)]
    [DataRow(CompareMode.LessThan, 4, 5, true)]
    [DataRow(CompareMode.LessThan, 5, 5, false)]
    [DataRow(CompareMode.LessThan, 6, 5, false)]
    [DataRow(CompareMode.LessThanOrEqual, 5, 5, true)]
    [DataRow(CompareMode.LessThanOrEqual, 4, 5, true)]
    [DataRow(CompareMode.LessThanOrEqual, 6, 5, false)]
    public void ConvertEvaluatesComparisonMode(CompareMode mode, int value, int input, bool expected)
    {
        CompareConverter converter = CreateConverter(mode);
        converter.Input = input;
        converter.True = true;
        converter.False = false;

        object? result = ((IValueConverter)converter).Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(expected, result);
    }

    [DataTestMethod]
    [DataRow(CompareMode.Equal, 5, 5, true)]
    [DataRow(CompareMode.Equal, 5, 6, false)]
    [DataRow(CompareMode.NotEqual, 5, 6, true)]
    [DataRow(CompareMode.NotEqual, 5, 5, false)]
    [DataRow(CompareMode.GreaterThan, 6, 5, true)]
    [DataRow(CompareMode.GreaterThan, 5, 5, false)]
    [DataRow(CompareMode.GreaterThanOrEqual, 5, 5, true)]
    [DataRow(CompareMode.GreaterThanOrEqual, 4, 5, false)]
    [DataRow(CompareMode.LessThan, 4, 5, true)]
    [DataRow(CompareMode.LessThan, 5, 5, false)]
    [DataRow(CompareMode.LessThanOrEqual, 5, 5, true)]
    [DataRow(CompareMode.LessThanOrEqual, 6, 5, false)]
    public void MatchEvaluatesComparisonMode(CompareMode mode, int value, int comparer, bool expected)
    {
        Assert.AreEqual(expected, CompareConverter.Match(value, comparer, mode));
    }

    [TestMethod]
    public void MatchReturnsFalseWhenEitherOperandIsNull()
    {
        foreach (CompareMode mode in Enum.GetValues<CompareMode>())
        {
            Assert.IsFalse(CompareConverter.Match(null, 5, mode));
            Assert.IsFalse(CompareConverter.Match(5, null, mode));
            Assert.IsFalse(CompareConverter.Match(null, null, mode));
        }
    }

    [TestMethod]
    public void MatchReturnsTrueForNullAndUnknownCompareMode()
    {
        Assert.IsTrue(CompareConverter.Match(1, 2, null));
        Assert.IsTrue(CompareConverter.Match(1, 2, (CompareMode)999));
    }

    [TestMethod]
    public void MatchComparesStringValues()
    {
        Assert.IsTrue(CompareConverter.Match("alpha", "beta", CompareMode.LessThan));
        Assert.IsTrue(CompareConverter.Match("beta", "alpha", CompareMode.GreaterThan));
        Assert.IsTrue(CompareConverter.Match("alpha", "alpha", CompareMode.Equal));
    }

    [TestMethod]
    public void MatchThrowsArgumentExceptionForIncompatibleComparableTypes()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => CompareConverter.Match(1, "1", CompareMode.Equal));
    }

    [TestMethod]
    public void ConvertReturnsFalseWhenValueOrInputIsNull()
    {
        foreach (CompareMode mode in Enum.GetValues<CompareMode>())
        {
            CompareConverter converter = CreateConverter(mode);
            converter.True = "match";
            converter.False = "no match";
            converter.Input = 5;

            Assert.AreEqual(
                "no match",
                ((IValueConverter)converter).Convert(null, typeof(string), null, CultureInfo.InvariantCulture));

            converter.Input = null;

            Assert.AreEqual(
                "no match",
                ((IValueConverter)converter).Convert(5, typeof(string), null, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionForNonComparableValue()
    {
        var converter = new EqualConverter { Input = 5 };

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert(new object(), typeof(bool), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, "current value type is not System.IComparable");
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionForIncompatibleComparableTypes()
    {
        var converter = new EqualConverter { Input = 5 };

        Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert("5", typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        var converter = new EqualConverter { Input = 5, True = true, False = false };
        var culture = CultureInfo.GetCultureInfo("de-DE");

        object? result = ((IValueConverter)converter).Convert(5, typeof(DateTime), new object(), culture);

        Assert.AreEqual(true, result);
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedExceptionForEveryCompareConverter()
    {
        foreach (CompareMode mode in Enum.GetValues<CompareMode>())
        {
            CompareConverter converter = CreateConverter(mode);

            Assert.ThrowsExactly<NotSupportedException>(
                () => ((IValueConverter)converter).ConvertBack(true, typeof(bool), null, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    public void ProvideValueReturnsTheSameConverterInstanceForEveryCompareConverter()
    {
        foreach (CompareMode mode in Enum.GetValues<CompareMode>())
        {
            CompareConverter converter = CreateConverter(mode);

            Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
        }
    }

    [TestMethod]
    public void MarkupExtensionsProvideConfiguredConverters()
    {
        AssertExtensionProvidesConverter(new EqualConverterExtension(), expectedForFive: "match", expectedForSix: "miss");
        AssertExtensionProvidesConverter(new NotEqualConverterExtension(), expectedForFive: "miss", expectedForSix: "match");
        AssertExtensionProvidesConverter(new GreaterThanConverterExtension(), expectedForFive: "miss", expectedForSix: "match");
        AssertExtensionProvidesConverter(new GreaterThanOrEqualConverterExtension(), expectedForFive: "match", expectedForSix: "match");
        AssertExtensionProvidesConverter(new LessThanConverterExtension(), expectedForFive: "miss", expectedForSix: "miss");
        AssertExtensionProvidesConverter(new LessThanOrEqualConverterExtension(), expectedForFive: "match", expectedForSix: "miss");
    }

    private static void AssertExtensionProvidesConverter<TConverter>(
        CompareConverterExtension<TConverter> extension,
        string expectedForFive,
        string expectedForSix)
        where TConverter : CompareConverter, new()
    {
        extension.Input = 5;
        extension.True = "match";
        extension.False = "miss";

        object providedValue = extension.ProvideValue(new EmptyServiceProvider());

        Assert.IsTrue(providedValue is TConverter, $"Expected {typeof(TConverter).Name}, but got {providedValue.GetType().Name}.");
        var converter = (TConverter)providedValue;
        Assert.AreEqual((object)5, converter.Input);
        Assert.AreEqual((object?)"match", converter.True);
        Assert.AreEqual((object?)"miss", converter.False);
        Assert.AreEqual(
            expectedForFive,
            ((IValueConverter)converter).Convert(5, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            expectedForSix,
            ((IValueConverter)converter).Convert(6, typeof(string), null, CultureInfo.InvariantCulture));
    }

    private static CompareConverter CreateConverter(CompareMode mode)
    {
        return mode switch
        {
            CompareMode.Equal => new EqualConverter(),
            CompareMode.NotEqual => new NotEqualConverter(),
            CompareMode.GreaterThan => new GreaterThanConverter(),
            CompareMode.GreaterThanOrEqual => new GreaterThanOrEqualConverter(),
            CompareMode.LessThan => new LessThanConverter(),
            CompareMode.LessThanOrEqual => new LessThanOrEqualConverter(),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported comparison mode."),
        };
    }
}
