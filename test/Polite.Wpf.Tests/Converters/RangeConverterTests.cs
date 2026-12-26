using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class RangeConverterTests
{
    [TestMethod]
    public void PropertiesHaveExpectedDefaults()
    {
        var converter = new RangeConverter();

        Assert.IsNull(converter.MinValue);
        Assert.IsNull(converter.MaxValue);
        Assert.IsFalse(converter.IncludeEquals);
        Assert.IsNull(converter.True);
        Assert.IsNull(converter.False);
    }

    [TestMethod]
    public void PropertiesCanBeSetAndReadBack()
    {
        object trueValue = new();
        object falseValue = new();
        var converter = new RangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = true,
            True = trueValue,
            False = falseValue,
        };

        Assert.AreEqual(1, converter.MinValue);
        Assert.AreEqual(10, converter.MaxValue);
        Assert.IsTrue(converter.IncludeEquals);
        Assert.AreSame(trueValue, converter.True);
        Assert.AreSame(falseValue, converter.False);
    }

    [TestMethod]
    [DataRow(0d, false)]
    [DataRow(1d, true)]
    [DataRow(5d, true)]
    [DataRow(10d, true)]
    [DataRow(11d, false)]
    public void ConvertIncludesBoundariesWhenIncludeEqualsIsTrue(double value, bool expected)
    {
        var converter = CreateBooleanConverter(includeEquals: true);

        object? result = Convert(converter, value);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow(0d, false)]
    [DataRow(1d, false)]
    [DataRow(5d, true)]
    [DataRow(10d, false)]
    [DataRow(11d, false)]
    public void ConvertExcludesBoundariesWhenIncludeEqualsIsFalse(double value, bool expected)
    {
        var converter = CreateBooleanConverter(includeEquals: false);

        object? result = Convert(converter, value);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void ConvertUsesConfiguredTrueAndFalseValues()
    {
        var converter = CreateConverter(includeEquals: true);

        Assert.AreEqual("inside", Convert(converter, 1));
        Assert.AreEqual("inside", Convert(converter, 5));
        Assert.AreEqual("inside", Convert(converter, 10));
        Assert.AreEqual("outside", Convert(converter, 0));
        Assert.AreEqual("outside", Convert(converter, 11));
    }

    [TestMethod]
    public void ConvertReturnsConfiguredObjectsForInsideAndOutsideValues()
    {
        object inside = new();
        object outside = new();
        var converter = new RangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = true,
            True = inside,
            False = outside,
        };

        Assert.AreSame(inside, Convert(converter, 5));
        Assert.AreSame(outside, Convert(converter, 11));
    }

    [TestMethod]
    public void ConvertSupportsAllNumericTypesAsValues()
    {
        var converter = CreateConverter(includeEquals: true, min: 0, max: 100);

        foreach (object numericValue in RangeConverterTestData.NumericValuesInRange)
        {
            Assert.AreEqual(
                "inside",
                Convert(converter, numericValue),
                $"Failed for in-range {numericValue.GetType().Name}.");
        }

        foreach (object numericValue in RangeConverterTestData.NumericValuesOutOfRange)
        {
            Assert.AreEqual(
                "outside",
                Convert(converter, numericValue),
                $"Failed for out-of-range {numericValue.GetType().Name}.");
        }
    }

    [TestMethod]
    public void ConvertSupportsAllNumericTypesAsBounds()
    {
        foreach ((IComparable min, IComparable max) in RangeConverterTestData.NumericBounds)
        {
            var inclusive = new RangeConverter
            {
                MinValue = min,
                MaxValue = max,
                IncludeEquals = true,
                True = true,
                False = false,
            };

            Assert.AreEqual(true, Convert(inclusive, 0), $"Failed for inclusive minimum with {min.GetType().Name} bounds.");
            Assert.AreEqual(true, Convert(inclusive, 50), $"Failed for inclusive middle with {min.GetType().Name} bounds.");
            Assert.AreEqual(true, Convert(inclusive, 100), $"Failed for inclusive maximum with {min.GetType().Name} bounds.");
            Assert.AreEqual(false, Convert(inclusive, -1), $"Failed for inclusive below-minimum with {min.GetType().Name} bounds.");
            Assert.AreEqual(false, Convert(inclusive, 101), $"Failed for inclusive above-maximum with {min.GetType().Name} bounds.");

            var exclusive = new RangeConverter
            {
                MinValue = min,
                MaxValue = max,
                IncludeEquals = false,
                True = true,
                False = false,
            };

            Assert.AreEqual(false, Convert(exclusive, 0), $"Failed for exclusive minimum with {min.GetType().Name} bounds.");
            Assert.AreEqual(true, Convert(exclusive, 50), $"Failed for exclusive middle with {min.GetType().Name} bounds.");
            Assert.AreEqual(false, Convert(exclusive, 100), $"Failed for exclusive maximum with {min.GetType().Name} bounds.");
        }
    }

    [TestMethod]
    public void ConvertSupportsDateTimeRange()
    {
        var min = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var max = new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        var middle = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        var inclusive = new RangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(inclusive, min));
        Assert.AreEqual(true, Convert(inclusive, middle));
        Assert.AreEqual(true, Convert(inclusive, max));
        Assert.AreEqual(false, Convert(inclusive, min.AddTicks(-1)));
        Assert.AreEqual(false, Convert(inclusive, max.AddTicks(1)));

        var exclusive = new RangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(exclusive, min));
        Assert.AreEqual(true, Convert(exclusive, middle));
        Assert.AreEqual(false, Convert(exclusive, max));
    }

    [TestMethod]
    public void ConvertSupportsStringRange()
    {
        var inclusive = new RangeConverter
        {
            MinValue = "b",
            MaxValue = "m",
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(inclusive, "b"));
        Assert.AreEqual(true, Convert(inclusive, "c"));
        Assert.AreEqual(true, Convert(inclusive, "m"));
        Assert.AreEqual(false, Convert(inclusive, "a"));
        Assert.AreEqual(false, Convert(inclusive, "n"));

        var exclusive = new RangeConverter
        {
            MinValue = "b",
            MaxValue = "m",
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(exclusive, "b"));
        Assert.AreEqual(true, Convert(exclusive, "c"));
        Assert.AreEqual(false, Convert(exclusive, "m"));
    }

    [TestMethod]
    public void ConvertSupportsOtherComparableTypes()
    {
        var versionConverter = new RangeConverter
        {
            MinValue = new Version(1, 0),
            MaxValue = new Version(2, 0),
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(versionConverter, new Version(1, 0)));
        Assert.AreEqual(true, Convert(versionConverter, new Version(1, 5)));
        Assert.AreEqual(true, Convert(versionConverter, new Version(2, 0)));
        Assert.AreEqual(false, Convert(versionConverter, new Version(0, 9)));
        Assert.AreEqual(false, Convert(versionConverter, new Version(2, 1)));

        var timeSpanConverter = new RangeConverter
        {
            MinValue = TimeSpan.FromMinutes(1),
            MaxValue = TimeSpan.FromMinutes(5),
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(timeSpanConverter, TimeSpan.FromMinutes(1)));
        Assert.AreEqual(true, Convert(timeSpanConverter, TimeSpan.FromMinutes(3)));
        Assert.AreEqual(false, Convert(timeSpanConverter, TimeSpan.FromMinutes(5)));

        var charConverter = new RangeConverter
        {
            MinValue = 'b',
            MaxValue = 'm',
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(charConverter, 'b'));
        Assert.AreEqual(true, Convert(charConverter, 'c'));
        Assert.AreEqual(true, Convert(charConverter, 'm'));
        Assert.AreEqual(false, Convert(charConverter, 'a'));
        Assert.AreEqual(false, Convert(charConverter, 'n'));
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        var converter = new RangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            True = "yes",
            False = "no",
        };

        object? result = ((IValueConverter)converter).Convert(
            5,
            typeof(DateTime),
            new object(),
            CultureInfo.GetCultureInfo("ja-JP"));

        Assert.AreEqual("yes", result);
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        var converter = new RangeConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack(true, typeof(double), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new RangeConverter();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    private static RangeConverter CreateBooleanConverter(bool includeEquals)
    {
        return new RangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
    }

    private static RangeConverter CreateConverter(bool includeEquals, int min = 1, int max = 10)
    {
        return new RangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = includeEquals,
            True = "inside",
            False = "outside",
        };
    }

    private static object? Convert(IValueConverter converter, object? value)
    {
        return converter.Convert(value!, typeof(bool), null, CultureInfo.InvariantCulture);
    }
}

[TestClass]
public sealed class OutOfRangeConverterTests
{
    [TestMethod]
    public void PropertiesHaveExpectedDefaults()
    {
        var converter = new OutOfRangeConverter();

        Assert.IsNull(converter.MinValue);
        Assert.IsNull(converter.MaxValue);
        Assert.IsFalse(converter.IncludeEquals);
        Assert.IsNull(converter.True);
        Assert.IsNull(converter.False);
    }

    [TestMethod]
    public void PropertiesCanBeSetAndReadBack()
    {
        object trueValue = new();
        object falseValue = new();
        var converter = new OutOfRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = true,
            True = trueValue,
            False = falseValue,
        };

        Assert.AreEqual(1, converter.MinValue);
        Assert.AreEqual(10, converter.MaxValue);
        Assert.IsTrue(converter.IncludeEquals);
        Assert.AreSame(trueValue, converter.True);
        Assert.AreSame(falseValue, converter.False);
    }

    [TestMethod]
    public void InheritsFromRangeConverter()
    {
        Assert.IsInstanceOfType<RangeConverter>(new OutOfRangeConverter());
    }

    [TestMethod]
    [DataRow(0d, true)]
    [DataRow(1d, false)]
    [DataRow(5d, false)]
    [DataRow(10d, false)]
    [DataRow(11d, true)]
    public void ConvertExcludesBoundariesFromRangeWhenIncludeEqualsIsTrue(double value, bool expected)
    {
        var converter = CreateBooleanConverter(includeEquals: true);

        object? result = Convert(converter, value);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow(0d, true)]
    [DataRow(1d, true)]
    [DataRow(5d, false)]
    [DataRow(10d, true)]
    [DataRow(11d, true)]
    public void ConvertIncludesBoundariesAsOutOfRangeWhenIncludeEqualsIsFalse(double value, bool expected)
    {
        var converter = CreateBooleanConverter(includeEquals: false);

        object? result = Convert(converter, value);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void ConvertUsesConfiguredTrueAndFalseValues()
    {
        var converter = CreateConverter(includeEquals: true);

        Assert.AreEqual("inside", Convert(converter, 1));
        Assert.AreEqual("inside", Convert(converter, 5));
        Assert.AreEqual("inside", Convert(converter, 10));
        Assert.AreEqual("outside", Convert(converter, 0));
        Assert.AreEqual("outside", Convert(converter, 11));
    }

    [TestMethod]
    public void ConvertReturnsConfiguredObjectsForInsideAndOutsideValues()
    {
        object inside = new();
        object outside = new();
        var converter = new OutOfRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = true,
            True = outside,
            False = inside,
        };

        Assert.AreSame(inside, Convert(converter, 5));
        Assert.AreSame(outside, Convert(converter, 11));
    }

    [TestMethod]
    public void ConvertSupportsAllNumericTypesAsValues()
    {
        var converter = CreateConverter(includeEquals: true, min: 0, max: 100);

        foreach (object numericValue in RangeConverterTestData.NumericValuesInRange)
        {
            Assert.AreEqual(
                "inside",
                Convert(converter, numericValue),
                $"Failed for in-range {numericValue.GetType().Name}.");
        }

        foreach (object numericValue in RangeConverterTestData.NumericValuesOutOfRange)
        {
            Assert.AreEqual(
                "outside",
                Convert(converter, numericValue),
                $"Failed for out-of-range {numericValue.GetType().Name}.");
        }
    }

    [TestMethod]
    public void ConvertSupportsAllNumericTypesAsBounds()
    {
        foreach ((IComparable min, IComparable max) in RangeConverterTestData.NumericBounds)
        {
            var inclusive = new OutOfRangeConverter
            {
                MinValue = min,
                MaxValue = max,
                IncludeEquals = true,
                True = true,
                False = false,
            };

            Assert.AreEqual(false, Convert(inclusive, 0), $"Failed for inclusive minimum with {min.GetType().Name} bounds.");
            Assert.AreEqual(false, Convert(inclusive, 50), $"Failed for inclusive middle with {min.GetType().Name} bounds.");
            Assert.AreEqual(false, Convert(inclusive, 100), $"Failed for inclusive maximum with {min.GetType().Name} bounds.");
            Assert.AreEqual(true, Convert(inclusive, -1), $"Failed for inclusive below-minimum with {min.GetType().Name} bounds.");
            Assert.AreEqual(true, Convert(inclusive, 101), $"Failed for inclusive above-maximum with {min.GetType().Name} bounds.");

            var exclusive = new OutOfRangeConverter
            {
                MinValue = min,
                MaxValue = max,
                IncludeEquals = false,
                True = true,
                False = false,
            };

            Assert.AreEqual(true, Convert(exclusive, 0), $"Failed for exclusive minimum with {min.GetType().Name} bounds.");
            Assert.AreEqual(false, Convert(exclusive, 50), $"Failed for exclusive middle with {min.GetType().Name} bounds.");
            Assert.AreEqual(true, Convert(exclusive, 100), $"Failed for exclusive maximum with {min.GetType().Name} bounds.");
        }
    }

    [TestMethod]
    public void ConvertSupportsDateTimeRange()
    {
        var min = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var max = new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        var middle = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        var inclusive = new OutOfRangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(inclusive, min));
        Assert.AreEqual(false, Convert(inclusive, middle));
        Assert.AreEqual(false, Convert(inclusive, max));
        Assert.AreEqual(true, Convert(inclusive, min.AddTicks(-1)));
        Assert.AreEqual(true, Convert(inclusive, max.AddTicks(1)));

        var exclusive = new OutOfRangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(exclusive, min));
        Assert.AreEqual(false, Convert(exclusive, middle));
        Assert.AreEqual(true, Convert(exclusive, max));
    }

    [TestMethod]
    public void ConvertSupportsStringRange()
    {
        var inclusive = new OutOfRangeConverter
        {
            MinValue = "b",
            MaxValue = "m",
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(inclusive, "b"));
        Assert.AreEqual(false, Convert(inclusive, "c"));
        Assert.AreEqual(false, Convert(inclusive, "m"));
        Assert.AreEqual(true, Convert(inclusive, "a"));
        Assert.AreEqual(true, Convert(inclusive, "n"));

        var exclusive = new OutOfRangeConverter
        {
            MinValue = "b",
            MaxValue = "m",
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(exclusive, "b"));
        Assert.AreEqual(false, Convert(exclusive, "c"));
        Assert.AreEqual(true, Convert(exclusive, "m"));
    }

    [TestMethod]
    public void ConvertSupportsOtherComparableTypes()
    {
        var versionConverter = new OutOfRangeConverter
        {
            MinValue = new Version(1, 0),
            MaxValue = new Version(2, 0),
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(versionConverter, new Version(1, 0)));
        Assert.AreEqual(false, Convert(versionConverter, new Version(1, 5)));
        Assert.AreEqual(false, Convert(versionConverter, new Version(2, 0)));
        Assert.AreEqual(true, Convert(versionConverter, new Version(0, 9)));
        Assert.AreEqual(true, Convert(versionConverter, new Version(2, 1)));

        var timeSpanConverter = new OutOfRangeConverter
        {
            MinValue = TimeSpan.FromMinutes(1),
            MaxValue = TimeSpan.FromMinutes(5),
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(timeSpanConverter, TimeSpan.FromMinutes(1)));
        Assert.AreEqual(false, Convert(timeSpanConverter, TimeSpan.FromMinutes(3)));
        Assert.AreEqual(true, Convert(timeSpanConverter, TimeSpan.FromMinutes(5)));

        var charConverter = new OutOfRangeConverter
        {
            MinValue = 'b',
            MaxValue = 'm',
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(charConverter, 'b'));
        Assert.AreEqual(false, Convert(charConverter, 'c'));
        Assert.AreEqual(false, Convert(charConverter, 'm'));
        Assert.AreEqual(true, Convert(charConverter, 'a'));
        Assert.AreEqual(true, Convert(charConverter, 'n'));
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            True = "yes",
            False = "no",
        };

        object? insideResult = ((IValueConverter)converter).Convert(
            5,
            typeof(DateTime),
            new object(),
            CultureInfo.GetCultureInfo("ja-JP"));
        object? outsideResult = ((IValueConverter)converter).Convert(
            50,
            typeof(DateTime),
            new object(),
            CultureInfo.GetCultureInfo("ja-JP"));

        Assert.AreEqual("no", insideResult);
        Assert.AreEqual("yes", outsideResult);
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        var converter = new OutOfRangeConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack(true, typeof(double), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new OutOfRangeConverter();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertIsLogicalComplementOfRangeConverterForNumericValues(bool includeEquals)
    {
        var range = new RangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        object[] values =
        [
            0,
            1,
            5,
            10,
            11,
            0.5d,
            1d,
            5d,
            10d,
            10.5d,
            0.5f,
            1f,
            5f,
            10f,
            10.5f,
            0m,
            1m,
            5m,
            10m,
            11m,
            (sbyte)5,
            (byte)5,
            (short)5,
            (ushort)5,
            (uint)5,
            (long)5,
            (ulong)5,
        ];

        foreach (object value in values)
        {
            object? rangeResult = Convert(range, value);
            object? outOfRangeResult = Convert(outOfRange, value);

            Assert.AreEqual(
                !(bool)rangeResult!,
                outOfRangeResult,
                $"Failed for {value} ({value.GetType().Name}) with IncludeEquals={includeEquals}.");
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertIsLogicalComplementOfRangeConverterForNonNumericValues(bool includeEquals)
    {
        var min = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var max = new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        var middle = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var range = new RangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        object[] values =
        [
            min.AddTicks(-1),
            min,
            middle,
            max,
            max.AddTicks(1),
        ];

        foreach (object value in values)
        {
            object? rangeResult = Convert(range, value);
            object? outOfRangeResult = Convert(outOfRange, value);

            Assert.AreEqual(
                !(bool)rangeResult!,
                outOfRangeResult,
                $"Failed for {value} with IncludeEquals={includeEquals}.");
        }
    }

    private static OutOfRangeConverter CreateBooleanConverter(bool includeEquals)
    {
        return new OutOfRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
    }

    private static OutOfRangeConverter CreateConverter(bool includeEquals, int min = 1, int max = 10)
    {
        return new OutOfRangeConverter
        {
            MinValue = min,
            MaxValue = max,
            IncludeEquals = includeEquals,
            True = "outside",
            False = "inside",
        };
    }

    private static object? Convert(IValueConverter converter, object? value)
    {
        return converter.Convert(value!, typeof(bool), null, CultureInfo.InvariantCulture);
    }
}

internal static class RangeConverterTestData
{
    public static object[] NumericValuesInRange =>
    [
        (sbyte)50,
        (byte)50,
        (short)50,
        (ushort)50,
        50,
        (uint)50,
        (long)50,
        (ulong)50,
        50f,
        50d,
        50m,
    ];

    public static object[] NumericValuesOutOfRange =>
    [
        (sbyte)101,
        (byte)101,
        (short)101,
        (ushort)101,
        101,
        (uint)101,
        (long)101,
        (ulong)101,
        101f,
        101d,
        101m,
    ];

    public static (IComparable Min, IComparable Max)[] NumericBounds =>
    [
        ((sbyte)0, (sbyte)100),
        ((byte)0, (byte)100),
        ((short)0, (short)100),
        ((ushort)0, (ushort)100),
        (0, 100),
        ((uint)0, (uint)100),
        ((long)0, (long)100),
        ((ulong)0, (ulong)100),
        (0f, 100f),
        (0d, 100d),
        (0m, 100m),
    ];
}
