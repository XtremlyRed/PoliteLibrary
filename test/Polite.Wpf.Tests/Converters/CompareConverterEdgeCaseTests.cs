using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class CompareConverterEdgeCaseTests
{
    [TestMethod]
    [DataRow(CompareMode.Equal, 1, 2, false)]
    [DataRow(CompareMode.Equal, 2, 2, true)]
    [DataRow(CompareMode.Equal, 3, 2, false)]
    [DataRow(CompareMode.NotEqual, 1, 2, true)]
    [DataRow(CompareMode.NotEqual, 2, 2, false)]
    [DataRow(CompareMode.NotEqual, 3, 2, true)]
    [DataRow(CompareMode.GreaterThan, 1, 2, false)]
    [DataRow(CompareMode.GreaterThan, 2, 2, false)]
    [DataRow(CompareMode.GreaterThan, 3, 2, true)]
    [DataRow(CompareMode.GreaterThanOrEqual, 1, 2, false)]
    [DataRow(CompareMode.GreaterThanOrEqual, 2, 2, true)]
    [DataRow(CompareMode.GreaterThanOrEqual, 3, 2, true)]
    [DataRow(CompareMode.LessThan, 1, 2, true)]
    [DataRow(CompareMode.LessThan, 2, 2, false)]
    [DataRow(CompareMode.LessThan, 3, 2, false)]
    [DataRow(CompareMode.LessThanOrEqual, 1, 2, true)]
    [DataRow(CompareMode.LessThanOrEqual, 2, 2, true)]
    [DataRow(CompareMode.LessThanOrEqual, 3, 2, false)]
    public void MatchFollowsCompleteTruthTableForEveryDefinedMode(
        CompareMode mode,
        int value,
        int comparer,
        bool expected)
    {
        Assert.AreEqual(expected, CompareConverter.Match(value, comparer, mode));
    }

    [TestMethod]
    public void MatchReturnsFalseWhenEitherOperandIsNullForEveryMode()
    {
        var modes = new CompareMode?[]
        {
            null,
            CompareMode.Equal,
            CompareMode.NotEqual,
            CompareMode.GreaterThan,
            CompareMode.GreaterThanOrEqual,
            CompareMode.LessThan,
            CompareMode.LessThanOrEqual,
            (CompareMode)999,
        };

        foreach (CompareMode? mode in modes)
        {
            Assert.IsFalse(CompareConverter.Match(null, 5, mode), $"value null failed for mode '{mode}'.");
            Assert.IsFalse(CompareConverter.Match(5, null, mode), $"comparer null failed for mode '{mode}'.");
            Assert.IsFalse(CompareConverter.Match(null, null, mode), $"both null failed for mode '{mode}'.");
        }
    }

    [TestMethod]
    public void MatchThrowsArgumentExceptionForIncompatibleComparableTypes()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => CompareConverter.Match(5, 5L, CompareMode.Equal));
        Assert.ThrowsExactly<ArgumentException>(
            () => CompareConverter.Match(5L, 5, CompareMode.GreaterThan));
        Assert.ThrowsExactly<ArgumentException>(
            () => CompareConverter.Match("5", 5, CompareMode.Equal));
    }

    [TestMethod]
    public void MatchSupportsDateTimeDecimalDoubleAndVersion()
    {
        var earlier = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var later = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        Assert.IsTrue(CompareConverter.Match(later, earlier, CompareMode.GreaterThan));
        Assert.IsFalse(CompareConverter.Match(later, earlier, CompareMode.LessThan));
        Assert.IsTrue(CompareConverter.Match(later, later, CompareMode.Equal));
        Assert.IsTrue(CompareConverter.Match(earlier, later, CompareMode.LessThanOrEqual));

        Assert.IsTrue(CompareConverter.Match(1.5m, 1.5m, CompareMode.Equal));
        Assert.IsTrue(CompareConverter.Match(1.5m, 1.6m, CompareMode.LessThan));
        Assert.IsTrue(CompareConverter.Match(1.0d, 1.0d, CompareMode.GreaterThanOrEqual));
        Assert.IsTrue(CompareConverter.Match(double.NaN, 1.0d, CompareMode.LessThan));
        Assert.IsTrue(CompareConverter.Match(1.0d, double.NaN, CompareMode.GreaterThan));
        Assert.IsFalse(CompareConverter.Match(double.NaN, 1.0d, CompareMode.Equal));
        Assert.IsTrue(CompareConverter.Match(new Version(2, 0), new Version(1, 9), CompareMode.GreaterThan));
        Assert.IsTrue(CompareConverter.Match(new Version(1, 9), new Version(2, 0), CompareMode.LessThan));
    }

    [TestMethod]
    public void MatchUsesLexicographicCompareToForStrings()
    {
        Assert.IsTrue(CompareConverter.Match("b", "a", CompareMode.GreaterThan));
        Assert.IsTrue(CompareConverter.Match("a", "b", CompareMode.LessThan));
        Assert.IsTrue(CompareConverter.Match("abc", "abc", CompareMode.Equal));
        Assert.IsTrue(CompareConverter.Match("abc", "abd", CompareMode.LessThan));
        Assert.IsTrue(CompareConverter.Match("abc", "ab", CompareMode.GreaterThan));
        Assert.IsTrue(CompareConverter.Match(string.Empty, "a", CompareMode.LessThan));
    }

    [TestMethod]
    public void ConvertReturnsFalseWhenInputIsNull()
    {
        IValueConverter[] converters =
        {
            new EqualConverter { Input = null, True = true, False = false },
            new NotEqualConverter { Input = null, True = true, False = false },
            new GreaterThanConverter { Input = null, True = true, False = false },
            new GreaterThanOrEqualConverter { Input = null, True = true, False = false },
            new LessThanConverter { Input = null, True = true, False = false },
            new LessThanOrEqualConverter { Input = null, True = true, False = false },
        };

        foreach (IValueConverter converter in converters)
        {
            Assert.AreEqual(false, converter.Convert(5, typeof(bool), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(false, converter.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    public void ConvertReturnsNullWhenTrueAndFalseAreNotConfigured()
    {
        IValueConverter[] converters =
        {
            new EqualConverter { Input = 5 },
            new NotEqualConverter { Input = 5 },
            new LessThanConverter { Input = 5 },
            new GreaterThanConverter { Input = 5 },
        };

        foreach (IValueConverter converter in converters)
        {
            Assert.IsNull(converter.Convert(5, typeof(object), null, CultureInfo.InvariantCulture));
            Assert.IsNull(converter.Convert(6, typeof(object), null, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    public void ConvertSupportsDateTimeDecimalAndDoubleInputs()
    {
        IValueConverter dateConverter = new GreaterThanConverter
        {
            Input = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            True = true,
            False = false,
        };

        Assert.AreEqual(
            true,
            dateConverter.Convert(new DateTime(2020, 1, 3, 0, 0, 0, DateTimeKind.Utc), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            false,
            dateConverter.Convert(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            false,
            dateConverter.Convert(new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc), typeof(bool), null, CultureInfo.InvariantCulture));

        IValueConverter decimalConverter = new LessThanOrEqualConverter { Input = 2.5m, True = "yes", False = "no" };
        Assert.AreEqual("yes", decimalConverter.Convert(2.5m, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("yes", decimalConverter.Convert(2.4m, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("no", decimalConverter.Convert(2.6m, typeof(string), null, CultureInfo.InvariantCulture));

        IValueConverter doubleConverter = new GreaterThanOrEqualConverter { Input = 1.5d, True = true, False = false };
        Assert.AreEqual(true, doubleConverter.Convert(1.5d, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, doubleConverter.Convert(1.4d, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void MarkupExtensionsCreateIndependentConfiguredConverters()
    {
        var cases = new (MarkupExtension Extension, Type ExpectedType, int MatchingValue, int NonMatchingValue)[]
        {
            (new EqualConverterExtension { Input = 5, True = "t", False = "f" }, typeof(EqualConverter), 5, 6),
            (new NotEqualConverterExtension { Input = 5, True = "t", False = "f" }, typeof(NotEqualConverter), 6, 5),
            (new GreaterThanConverterExtension { Input = 5, True = "t", False = "f" }, typeof(GreaterThanConverter), 6, 5),
            (new GreaterThanOrEqualConverterExtension { Input = 5, True = "t", False = "f" }, typeof(GreaterThanOrEqualConverter), 5, 4),
            (new LessThanConverterExtension { Input = 5, True = "t", False = "f" }, typeof(LessThanConverter), 4, 5),
            (new LessThanOrEqualConverterExtension { Input = 5, True = "t", False = "f" }, typeof(LessThanOrEqualConverter), 5, 6),
        };

        foreach (var item in cases)
        {
            object first = item.Extension.ProvideValue(null!);
            object second = item.Extension.ProvideValue(new EmptyServiceProvider());

            Assert.IsTrue(item.ExpectedType.IsInstanceOfType(first));
            Assert.IsTrue(item.ExpectedType.IsInstanceOfType(second));
            Assert.AreNotSame(first, second);

            var converter = (CompareConverter)first;
            Assert.AreEqual(5, converter.Input);
            Assert.AreEqual("t", converter.True);
            Assert.AreEqual("f", converter.False);

            var valueConverter = (IValueConverter)converter;
            Assert.AreEqual("t", valueConverter.Convert(item.MatchingValue, typeof(object), null, CultureInfo.InvariantCulture));
            Assert.AreEqual("f", valueConverter.Convert(item.NonMatchingValue, typeof(object), null, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    public void MarkupExtensionWithoutInputAlwaysReturnsFalseValue()
    {
        var extension = new EqualConverterExtension { True = "yes", False = "no" };

        object provided = extension.ProvideValue(null!);
        var converter = (IValueConverter)provided;

        Assert.AreEqual("no", converter.Convert(5, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("no", converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.IsNull(((CompareConverter)converter).Input);
    }

    [TestMethod]
    public void CompareModeValuesAreStable()
    {
        CompareMode[] modes = Enum.GetValues<CompareMode>();

        CollectionAssert.AreEqual(
            new[]
            {
                CompareMode.Equal,
                CompareMode.NotEqual,
                CompareMode.GreaterThan,
                CompareMode.GreaterThanOrEqual,
                CompareMode.LessThan,
                CompareMode.LessThanOrEqual,
            },
            modes);
        Assert.AreEqual(0, (int)CompareMode.Equal);
        Assert.AreEqual(1, (int)CompareMode.NotEqual);
        Assert.AreEqual(2, (int)CompareMode.GreaterThan);
        Assert.AreEqual(3, (int)CompareMode.GreaterThanOrEqual);
        Assert.AreEqual(4, (int)CompareMode.LessThan);
        Assert.AreEqual(5, (int)CompareMode.LessThanOrEqual);
    }
}
