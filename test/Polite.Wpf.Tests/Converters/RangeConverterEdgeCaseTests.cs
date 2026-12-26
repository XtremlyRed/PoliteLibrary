using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class RangeConverterEdgeCaseTests
{
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    public void ConvertThrowsInvalidOperationExceptionWhenBoundsAreMissing(bool setMin, bool setMax)
    {
        IValueConverter[] converters =
        [
            new RangeConverter(),
            new OutOfRangeConverter(),
        ];

        foreach (IValueConverter converter in converters)
        {
            var rangeConverter = (RangeConverter)converter;
            if (setMin)
            {
                rangeConverter.MinValue = 0;
            }

            if (setMax)
            {
                rangeConverter.MaxValue = 10;
            }

            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(
                () => converter.Convert(5, typeof(bool), null, CultureInfo.InvariantCulture));

            Assert.AreEqual("MinValue and MaxValue must be set before conversion.", exception.Message);
        }
    }

    [TestMethod]
    public void ConvertValidatesBoundsBeforeValue()
    {
        IValueConverter[] converters =
        [
            new RangeConverter(),
            new OutOfRangeConverter(),
        ];

        foreach (IValueConverter converter in converters)
        {
            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(
                () => converter.Convert(new object(), typeof(bool), null, CultureInfo.InvariantCulture));

            Assert.AreEqual("MinValue and MaxValue must be set before conversion.", exception.Message);
        }
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionWhenValueIsNull()
    {
        IValueConverter[] converters =
        [
            new RangeConverter { MinValue = 0, MaxValue = 10 },
            new OutOfRangeConverter { MinValue = 0, MaxValue = 10 },
        ];

        foreach (IValueConverter converter in converters)
        {
            ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
                () => converter.Convert(null!, typeof(bool), null, CultureInfo.InvariantCulture));

            Assert.AreEqual("value must be IComparable", exception.Message);
        }
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionWhenValueIsNotComparable()
    {
        IValueConverter[] converters =
        [
            new RangeConverter { MinValue = 0, MaxValue = 10 },
            new OutOfRangeConverter { MinValue = 0, MaxValue = 10 },
        ];
        object[] values =
        [
            new object(),
            new List<int> { 1, 2, 3 },
        ];

        foreach (IValueConverter converter in converters)
        {
            foreach (object value in values)
            {
                ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
                    () => converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture));

                Assert.AreEqual("value must be IComparable", exception.Message);
            }
        }
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionWhenComparableTypesAreIncompatible()
    {
        IValueConverter[] converters =
        [
            new RangeConverter
            {
                MinValue = new DateTime(2024, 1, 1),
                MaxValue = new DateTime(2024, 12, 31),
            },
            new OutOfRangeConverter
            {
                MinValue = new DateTime(2024, 1, 1),
                MaxValue = new DateTime(2024, 12, 31),
            },
        ];
        object[] values =
        [
            "2024-06-01",
            5,
        ];

        foreach (IValueConverter converter in converters)
        {
            foreach (object value in values)
            {
                Assert.ThrowsExactly<ArgumentException>(
                    () => converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture));
            }
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertHandlesInvertedRange(bool includeEquals)
    {
        var range = new RangeConverter
        {
            MinValue = 10,
            MaxValue = 1,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = 10,
            MaxValue = 1,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        double[] values = [5d, 10d, 1d, -100d, 100d];

        foreach (double value in values)
        {
            Assert.AreEqual(false, Convert(range, value), $"Range failed for {value}.");
            Assert.AreEqual(true, Convert(outOfRange, value), $"OutOfRange failed for {value}.");
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertHandlesSinglePointRange(bool includeEquals)
    {
        var range = new RangeConverter
        {
            MinValue = 5,
            MaxValue = 5,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = 5,
            MaxValue = 5,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        object[] equalValues =
        [
            5,
            5d,
            5m,
            5f,
            (sbyte)5,
            (byte)5,
            (short)5,
            (ushort)5,
            (uint)5,
            (long)5,
            (ulong)5,
        ];

        foreach (object value in equalValues)
        {
            Assert.AreEqual(includeEquals, Convert(range, value), $"Range failed for {value.GetType().Name}.");
            Assert.AreEqual(!includeEquals, Convert(outOfRange, value), $"OutOfRange failed for {value.GetType().Name}.");
        }

        double[] differentValues = [4.999d, 5.001d];
        foreach (double value in differentValues)
        {
            Assert.AreEqual(false, Convert(range, value));
            Assert.AreEqual(true, Convert(outOfRange, value));
        }

        var date = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var dateRange = new RangeConverter
        {
            MinValue = date,
            MaxValue = date,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        var dateOutOfRange = new OutOfRangeConverter
        {
            MinValue = date,
            MaxValue = date,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };

        Assert.AreEqual(includeEquals, Convert(dateRange, date));
        Assert.AreEqual(!includeEquals, Convert(dateOutOfRange, date));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertReturnsFalseForNaNValues(bool includeEquals)
    {
        IValueConverter[] converters =
        [
            new RangeConverter
            {
                MinValue = 0,
                MaxValue = 10,
                IncludeEquals = includeEquals,
                True = true,
                False = false,
            },
            new OutOfRangeConverter
            {
                MinValue = 0,
                MaxValue = 10,
                IncludeEquals = includeEquals,
                True = true,
                False = false,
            },
        ];

        foreach (IValueConverter converter in converters)
        {
            Assert.AreEqual(false, Convert(converter, double.NaN));
            Assert.AreEqual(false, Convert(converter, float.NaN));
        }
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertReturnsFalseForNaNBounds(bool includeEquals)
    {
        (IComparable Min, IComparable Max)[] bounds =
        [
            (double.NaN, 10d),
            (0d, double.NaN),
            (float.NaN, 10f),
            (0f, float.NaN),
            (double.NaN, double.NaN),
        ];

        foreach ((IComparable min, IComparable max) in bounds)
        {
            IValueConverter[] converters =
            [
                new RangeConverter
                {
                    MinValue = min,
                    MaxValue = max,
                    IncludeEquals = includeEquals,
                    True = true,
                    False = false,
                },
                new OutOfRangeConverter
                {
                    MinValue = min,
                    MaxValue = max,
                    IncludeEquals = includeEquals,
                    True = true,
                    False = false,
                },
            ];

            foreach (IValueConverter converter in converters)
            {
                Assert.AreEqual(false, Convert(converter, 5d));
            }
        }
    }

    [TestMethod]
    public void ConvertHandlesInfiniteValuesAgainstFiniteBounds()
    {
        var range = new RangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(range, double.PositiveInfinity));
        Assert.AreEqual(false, Convert(range, double.NegativeInfinity));
        Assert.AreEqual(false, Convert(range, float.PositiveInfinity));
        Assert.AreEqual(false, Convert(range, float.NegativeInfinity));
        Assert.AreEqual(true, Convert(outOfRange, double.PositiveInfinity));
        Assert.AreEqual(true, Convert(outOfRange, double.NegativeInfinity));
        Assert.AreEqual(true, Convert(outOfRange, float.PositiveInfinity));
        Assert.AreEqual(true, Convert(outOfRange, float.NegativeInfinity));
    }

    [TestMethod]
    public void ConvertHandlesInfiniteBounds()
    {
        var range = new RangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = double.PositiveInfinity,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = double.PositiveInfinity,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        double[] values = [double.NegativeInfinity, -1e300d, 0d, 1e300d, double.PositiveInfinity];

        foreach (double value in values)
        {
            Assert.AreEqual(true, Convert(range, value));
            Assert.AreEqual(false, Convert(outOfRange, value));
        }

        var halfRange = new RangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = 10d,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        var halfOutOfRange = new OutOfRangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = 10d,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(halfRange, double.NegativeInfinity));
        Assert.AreEqual(true, Convert(halfRange, -1e300d));
        Assert.AreEqual(true, Convert(halfRange, 10d));
        Assert.AreEqual(false, Convert(halfRange, 10.001d));
        Assert.AreEqual(false, Convert(halfRange, double.PositiveInfinity));
        Assert.AreEqual(false, Convert(halfOutOfRange, double.NegativeInfinity));
        Assert.AreEqual(false, Convert(halfOutOfRange, -1e300d));
        Assert.AreEqual(false, Convert(halfOutOfRange, 10d));
        Assert.AreEqual(true, Convert(halfOutOfRange, 10.001d));
        Assert.AreEqual(true, Convert(halfOutOfRange, double.PositiveInfinity));
    }

    [TestMethod]
    public void ConvertExcludesInfiniteBoundariesWhenIncludeEqualsIsFalse()
    {
        var range = new RangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = double.PositiveInfinity,
            IncludeEquals = false,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = double.NegativeInfinity,
            MaxValue = double.PositiveInfinity,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(range, double.NegativeInfinity));
        Assert.AreEqual(true, Convert(range, 0d));
        Assert.AreEqual(false, Convert(range, double.PositiveInfinity));
        Assert.AreEqual(true, Convert(outOfRange, double.NegativeInfinity));
        Assert.AreEqual(false, Convert(outOfRange, 0d));
        Assert.AreEqual(true, Convert(outOfRange, double.PositiveInfinity));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ConvertSupportsNegativeAndFractionalRanges(bool includeEquals)
    {
        var range = new RangeConverter
        {
            MinValue = -10.5,
            MaxValue = -2.5,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };
        var outOfRange = new OutOfRangeConverter
        {
            MinValue = -10.5,
            MaxValue = -2.5,
            IncludeEquals = includeEquals,
            True = true,
            False = false,
        };

        Assert.AreEqual(includeEquals, Convert(range, -10.5d));
        Assert.AreEqual(true, Convert(range, -5d));
        Assert.AreEqual(includeEquals, Convert(range, -2.5d));
        Assert.AreEqual(false, Convert(range, -10.6d));
        Assert.AreEqual(false, Convert(range, -2.4d));
        Assert.AreEqual(false, Convert(range, 0d));

        Assert.AreEqual(!includeEquals, Convert(outOfRange, -10.5d));
        Assert.AreEqual(false, Convert(outOfRange, -5d));
        Assert.AreEqual(!includeEquals, Convert(outOfRange, -2.5d));
        Assert.AreEqual(true, Convert(outOfRange, -10.6d));
        Assert.AreEqual(true, Convert(outOfRange, -2.4d));
        Assert.AreEqual(true, Convert(outOfRange, 0d));
    }

    [TestMethod]
    public void ConvertHandlesDecimalAndExtremeValues()
    {
        var decimalRange = new RangeConverter
        {
            MinValue = 0.1m,
            MaxValue = 0.2m,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        var decimalOutOfRange = new OutOfRangeConverter
        {
            MinValue = 0.1m,
            MaxValue = 0.2m,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(decimalRange, 0.1m));
        Assert.AreEqual(true, Convert(decimalRange, 0.2m));
        Assert.AreEqual(false, Convert(decimalRange, 0.3m));
        Assert.AreEqual(false, Convert(decimalOutOfRange, 0.1m));
        Assert.AreEqual(false, Convert(decimalOutOfRange, 0.2m));
        Assert.AreEqual(true, Convert(decimalOutOfRange, 0.3m));

        var maxRange = new RangeConverter
        {
            MinValue = 0,
            MaxValue = double.MaxValue,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        var maxOutOfRange = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = double.MaxValue,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        object[] largeValues = [ulong.MaxValue, long.MaxValue, decimal.MaxValue];

        foreach (object value in largeValues)
        {
            Assert.AreEqual(true, Convert(maxRange, value), $"Max range failed for {value.GetType().Name}.");
            Assert.AreEqual(false, Convert(maxOutOfRange, value), $"Max out-of-range failed for {value.GetType().Name}.");
        }

        Assert.AreEqual(false, Convert(maxRange, double.PositiveInfinity));
        Assert.AreEqual(true, Convert(maxOutOfRange, double.PositiveInfinity));

        var minRange = new RangeConverter
        {
            MinValue = double.MinValue,
            MaxValue = 0,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        var minOutOfRange = new OutOfRangeConverter
        {
            MinValue = double.MinValue,
            MaxValue = 0,
            IncludeEquals = true,
            True = true,
            False = false,
        };
        object[] smallValues = [long.MinValue, decimal.MinValue];

        foreach (object value in smallValues)
        {
            Assert.AreEqual(true, Convert(minRange, value), $"Min range failed for {value.GetType().Name}.");
            Assert.AreEqual(false, Convert(minOutOfRange, value), $"Min out-of-range failed for {value.GetType().Name}.");
        }

        Assert.AreEqual(false, Convert(minRange, double.NegativeInfinity));
        Assert.AreEqual(true, Convert(minOutOfRange, double.NegativeInfinity));
    }

    [TestMethod]
    public void ConvertReturnsNullWhenTrueAndFalseAreNotConfigured()
    {
        IValueConverter[] converters =
        [
            new RangeConverter
            {
                MinValue = 0,
                MaxValue = 10,
                IncludeEquals = true,
            },
            new OutOfRangeConverter
            {
                MinValue = 0,
                MaxValue = 10,
                IncludeEquals = true,
            },
        ];

        foreach (IValueConverter converter in converters)
        {
            var rangeConverter = (RangeConverter)converter;
            Assert.IsNull(rangeConverter.True);
            Assert.IsNull(rangeConverter.False);
            Assert.IsNull(Convert(converter, 5d));
            Assert.IsNull(Convert(converter, 50d));
        }
    }

    [TestMethod]
    public void ConvertReturnsNullOnlyForUnconfiguredBranch()
    {
        var range = new RangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = "inside",
        };

        Assert.AreEqual("inside", Convert(range, 5d));
        Assert.IsNull(Convert(range, 50d));

        var outOfRangeWithFalse = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            False = "inside",
        };

        Assert.AreEqual("inside", Convert(outOfRangeWithFalse, 5d));
        Assert.IsNull(Convert(outOfRangeWithFalse, 50d));

        var outOfRangeWithTrue = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = "outside",
        };

        Assert.IsNull(Convert(outOfRangeWithTrue, 5d));
        Assert.AreEqual("outside", Convert(outOfRangeWithTrue, 50d));
    }

    [TestMethod]
    public void ConvertReflectsPropertyChangesBetweenCalls()
    {
        var range = new RangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(true, Convert(range, 5));
        range.MaxValue = 4;
        Assert.AreEqual(false, Convert(range, 5));
        range.MinValue = 5;
        range.MaxValue = 5;
        range.IncludeEquals = false;
        Assert.AreEqual(false, Convert(range, 5));
        range.IncludeEquals = true;
        Assert.AreEqual(true, Convert(range, 5));
        range.True = "yes";
        range.False = "no";
        Assert.AreEqual("yes", Convert(range, 5));
        Assert.AreEqual("no", Convert(range, 6));

        var outOfRange = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        Assert.AreEqual(false, Convert(outOfRange, 5));
        outOfRange.MaxValue = 4;
        Assert.AreEqual(true, Convert(outOfRange, 5));
        outOfRange.MinValue = 5;
        outOfRange.MaxValue = 5;
        outOfRange.IncludeEquals = false;
        Assert.AreEqual(true, Convert(outOfRange, 5));
        outOfRange.IncludeEquals = true;
        Assert.AreEqual(false, Convert(outOfRange, 5));
        outOfRange.True = "outside";
        outOfRange.False = "inside";
        Assert.AreEqual("inside", Convert(outOfRange, 5));
        Assert.AreEqual("outside", Convert(outOfRange, 6));
    }

    [TestMethod]
    public void ProvideValueReturnsSelfAndIgnoresServiceProvider()
    {
        var range = new RangeConverter();
        var outOfRange = new OutOfRangeConverter();

        Assert.AreSame(range, range.ProvideValue(null!));
        Assert.AreSame(range, range.ProvideValue(new EmptyServiceProvider()));
        Assert.AreSame(outOfRange, outOfRange.ProvideValue(null!));
        Assert.AreSame(outOfRange, outOfRange.ProvideValue(new EmptyServiceProvider()));
    }

    private static object? Convert(IValueConverter converter, object? value)
    {
        return converter.Convert(value!, typeof(bool), null, CultureInfo.InvariantCulture);
    }
}
