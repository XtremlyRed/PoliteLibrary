using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class InRangeConverterEdgeCaseTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertReturnsFalseWhenMinimumExceedsMaximum(bool includeEquals)
    {
        var converter = new InRangeConverter
        {
            MinValue = 10,
            MaxValue = 1,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(converter, 5d));
        Assert.AreEqual(false, Convert(converter, 10d));
        Assert.AreEqual(false, Convert(converter, 1d));
        Assert.AreEqual(false, Convert(converter, -100d));
        Assert.AreEqual(false, Convert(converter, 100d));
    }

    [TestMethod]
    public void ConvertIncludesSinglePointRangeWhenIncludeEqualsIsTrue()
    {
        var converter = new InRangeConverter
        {
            MinValue = 5,
            MaxValue = 5,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(converter, 5d));
        Assert.AreEqual(true, Convert(converter, 5));
        Assert.AreEqual(true, Convert(converter, 5m));
        Assert.AreEqual(false, Convert(converter, 4.999d));
        Assert.AreEqual(false, Convert(converter, 5.001d));
    }

    [TestMethod]
    public void ConvertExcludesSinglePointRangeWhenIncludeEqualsIsFalse()
    {
        var converter = new InRangeConverter
        {
            MinValue = 5,
            MaxValue = 5,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(converter, 5d));
        Assert.AreEqual(false, Convert(converter, 4.999d));
        Assert.AreEqual(false, Convert(converter, 5.001d));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertReturnsFalseForNaN(bool includeEquals)
    {
        var converter = new InRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(converter, double.NaN));
        Assert.AreEqual(false, Convert(converter, float.NaN));
    }

    [TestMethod]
    public void ConvertHandlesInfiniteBoundsAndValues()
    {
        var bounded = new InRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(bounded, double.PositiveInfinity));
        Assert.AreEqual(false, Convert(bounded, double.NegativeInfinity));

        var unbounded = new InRangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(unbounded, double.NegativeInfinity));
        Assert.AreEqual(true, Convert(unbounded, -1e300d));
        Assert.AreEqual(false, Convert(unbounded, double.PositiveInfinity));
    }

    [TestMethod]
    public void ConvertSupportsNegativeAndFractionalRanges()
    {
        var inclusive = new InRangeConverter
        {
            MinValue = -10.5,
            MaxValue = -2.5,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(inclusive, -10.5d));
        Assert.AreEqual(true, Convert(inclusive, -5d));
        Assert.AreEqual(true, Convert(inclusive, -2.5d));
        Assert.AreEqual(false, Convert(inclusive, -10.6d));
        Assert.AreEqual(false, Convert(inclusive, -2.4d));
        Assert.AreEqual(false, Convert(inclusive, 0d));

        var exclusive = new InRangeConverter
        {
            MinValue = -10.5,
            MaxValue = -2.5,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(exclusive, -10.5d));
        Assert.AreEqual(true, Convert(exclusive, -5d));
        Assert.AreEqual(false, Convert(exclusive, -2.5d));
    }

    [TestMethod]
    public void ConvertHandlesDecimalAndExtremeValues()
    {
        var converter = new InRangeConverter
        {
            MinValue = 0.1,
            MaxValue = 0.2,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(converter, 0.1m));
        Assert.AreEqual(true, Convert(converter, 0.2m));
        Assert.AreEqual(false, Convert(converter, 0.3m));

        var maxRange = new InRangeConverter
        {
            MinValue = 0,
            MaxValue = double.MaxValue,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(maxRange, ulong.MaxValue));
        Assert.AreEqual(true, Convert(maxRange, long.MaxValue));
        Assert.AreEqual(true, Convert(maxRange, decimal.MaxValue));

        var minRange = new InRangeConverter
        {
            MinValue = double.MinValue,
            MaxValue = 0,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(minRange, long.MinValue));
        Assert.AreEqual(true, Convert(minRange, decimal.MinValue));
    }

    [TestMethod]
    public void ConvertReturnsNullWhenTrueAndFalseAreNotConfigured()
    {
        var converter = new InRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
        };

        Assert.IsNull(converter.True);
        Assert.IsNull(converter.False);
        Assert.IsNull(Convert(converter, 5d));
        Assert.IsNull(Convert(converter, 50d));
    }

    [TestMethod]
    public void ProvideValueReturnsSelfAndIgnoresServiceProvider()
    {
        var converter = new InRangeConverter();

        Assert.AreSame(converter, converter.ProvideValue(null!));
        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    private static object? Convert(IValueConverter converter, object value)
    {
        return converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);
    }
}

[TestClass]
public sealed class OutOfRangeConverterEdgeCaseTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertReturnsTrueForValuesOutsideInvertedRange(bool includeEquals)
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 10,
            MaxValue = 1,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(converter, 5d));
        Assert.AreEqual(true, Convert(converter, 10d));
        Assert.AreEqual(true, Convert(converter, 1d));
        Assert.AreEqual(true, Convert(converter, -100d));
        Assert.AreEqual(true, Convert(converter, 100d));
    }

    [TestMethod]
    public void ConvertTreatsSinglePointRangeAsBoundaryWhenIncludeEqualsIsTrue()
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 5,
            MaxValue = 5,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(converter, 5d));
        Assert.AreEqual(false, Convert(converter, 5));
        Assert.AreEqual(true, Convert(converter, 4.999d));
        Assert.AreEqual(true, Convert(converter, 5.001d));
    }

    [TestMethod]
    public void ConvertTreatsSinglePointRangeAsAlwaysOutOfRangeWhenIncludeEqualsIsFalse()
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 5,
            MaxValue = 5,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(converter, 5d));
        Assert.AreEqual(true, Convert(converter, 4.999d));
        Assert.AreEqual(true, Convert(converter, 5.001d));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertReturnsFalseForNaN(bool includeEquals)
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(converter, double.NaN));
        Assert.AreEqual(false, Convert(converter, float.NaN));
    }

    [TestMethod]
    public void ConvertHandlesInfiniteBoundsAndValues()
    {
        var bounded = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(bounded, double.PositiveInfinity));
        Assert.AreEqual(true, Convert(bounded, double.NegativeInfinity));

        var unbounded = new OutOfRangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = double.PositiveInfinity,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(unbounded, double.NegativeInfinity));
        Assert.AreEqual(false, Convert(unbounded, 0d));
        Assert.AreEqual(false, Convert(unbounded, double.PositiveInfinity));
    }

    [TestMethod]
    public void ConvertSupportsNegativeAndFractionalRanges()
    {
        var inclusive = new OutOfRangeConverter
        {
            MinValue = -10.5,
            MaxValue = -2.5,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(inclusive, -10.5d));
        Assert.AreEqual(false, Convert(inclusive, -5d));
        Assert.AreEqual(false, Convert(inclusive, -2.5d));
        Assert.AreEqual(true, Convert(inclusive, -10.6d));
        Assert.AreEqual(true, Convert(inclusive, -2.4d));
        Assert.AreEqual(true, Convert(inclusive, 0d));

        var exclusive = new OutOfRangeConverter
        {
            MinValue = -10.5,
            MaxValue = -2.5,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(exclusive, -10.5d));
        Assert.AreEqual(false, Convert(exclusive, -5d));
        Assert.AreEqual(true, Convert(exclusive, -2.5d));
    }

    [TestMethod]
    public void ConvertHandlesDecimalAndExtremeValues()
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 0.1,
            MaxValue = 0.2,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(converter, 0.1m));
        Assert.AreEqual(false, Convert(converter, 0.2m));
        Assert.AreEqual(true, Convert(converter, 0.3m));

        var maxRange = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = double.MaxValue,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(maxRange, ulong.MaxValue));
        Assert.AreEqual(false, Convert(maxRange, decimal.MaxValue));

        var minRange = new OutOfRangeConverter
        {
            MinValue = double.MinValue,
            MaxValue = 0,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(minRange, long.MinValue));
        Assert.AreEqual(false, Convert(minRange, decimal.MinValue));
    }

    [TestMethod]
    public void ConvertReturnsNullWhenTrueAndFalseAreNotConfigured()
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
        };

        Assert.IsNull(converter.True);
        Assert.IsNull(converter.False);
        Assert.IsNull(Convert(converter, 5d));
        Assert.IsNull(Convert(converter, 50d));
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionForNonNumericStructs()
    {
        IValueConverter[] converters =
        {
            new InRangeConverter { MinValue = 0, MaxValue = 10 },
            new OutOfRangeConverter { MinValue = 0, MaxValue = 10 },
        };

        object[] values = { DateTime.Now, TimeSpan.Zero, Guid.Empty, DayOfWeek.Monday };

        foreach (IValueConverter converter in converters)
        {
            foreach (object value in values)
            {
                ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
                    () => converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture));
                Assert.AreEqual("invalid number type", exception.Message);
            }
        }
    }

    [TestMethod]
    public void ProvideValueReturnsSelfAndIgnoresServiceProvider()
    {
        var converter = new OutOfRangeConverter();

        Assert.AreSame(converter, converter.ProvideValue(null!));
        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    private static object? Convert(IValueConverter converter, object value)
    {
        return converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);
    }
}
