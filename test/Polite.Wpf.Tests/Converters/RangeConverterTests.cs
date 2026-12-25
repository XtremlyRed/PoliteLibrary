using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class InRangeConverterTests
{
    [TestMethod]
    public void PropertiesHaveExpectedDefaults()
    {
        var converter = new InRangeConverter();

        Assert.AreEqual(0d, converter.MinValue);
        Assert.AreEqual(0d, converter.MaxValue);
        Assert.IsFalse(converter.IncludeEquals);
    }

    [DataTestMethod]
    [DataRow(0d, false)]
    [DataRow(1d, true)]
    [DataRow(5d, true)]
    [DataRow(10d, true)]
    [DataRow(11d, false)]
    public void ConvertIncludesBoundariesWhenIncludeEqualsIsTrue(double value, bool expected)
    {
        var converter = new InRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        object? result = ((IValueConverter)converter).Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(expected, result);
    }

    [DataTestMethod]
    [DataRow(0d, false)]
    [DataRow(1d, false)]
    [DataRow(5d, true)]
    [DataRow(10d, false)]
    [DataRow(11d, false)]
    public void ConvertExcludesBoundariesWhenIncludeEqualsIsFalse(double value, bool expected)
    {
        var converter = new InRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        object? result = ((IValueConverter)converter).Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void ConvertSupportsAllNumericTypes()
    {
        var converter = new InRangeConverter
        {
            MinValue = 0,
            MaxValue = 100,
            IncludeEquals = true,
            True = "in range",
            False = "out of range",
        };
        IValueConverter valueConverter = converter;

        object[] numericValues =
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

        foreach (object numericValue in numericValues)
        {
            Assert.AreEqual(
                "in range",
                valueConverter.Convert(numericValue, typeof(string), null, CultureInfo.InvariantCulture),
                $"Failed for {numericValue.GetType().Name}.");
        }
    }

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("5")]
    [DataRow(true)]
    [DataRow('5')]
    public void ConvertThrowsArgumentExceptionForInvalidNumberTypes(object? value)
    {
        var converter = new InRangeConverter { MinValue = 0, MaxValue = 10 };

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert(value!, typeof(bool), null, CultureInfo.InvariantCulture));

        Assert.AreEqual("invalid number type", exception.Message);
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        var converter = new InRangeConverter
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
        var converter = new InRangeConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack(true, typeof(double), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new InRangeConverter();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }
}

[TestClass]
public sealed class OutOfRangeConverterTests
{
    [TestMethod]
    public void PropertiesHaveExpectedDefaults()
    {
        var converter = new OutOfRangeConverter();

        Assert.AreEqual(0d, converter.MinValue);
        Assert.AreEqual(0d, converter.MaxValue);
        Assert.IsFalse(converter.IncludeEquals);
    }

    [DataTestMethod]
    [DataRow(0d, true)]
    [DataRow(1d, false)]
    [DataRow(5d, false)]
    [DataRow(10d, false)]
    [DataRow(11d, true)]
    public void ConvertExcludesBoundariesFromRangeWhenIncludeEqualsIsTrue(double value, bool expected)
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = true,
            True = true,
            False = false,
        };

        object? result = ((IValueConverter)converter).Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(expected, result);
    }

    [DataTestMethod]
    [DataRow(0d, true)]
    [DataRow(1d, true)]
    [DataRow(5d, false)]
    [DataRow(10d, true)]
    [DataRow(11d, true)]
    public void ConvertIncludesBoundariesAsOutOfRangeWhenIncludeEqualsIsFalse(double value, bool expected)
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 1,
            MaxValue = 10,
            IncludeEquals = false,
            True = true,
            False = false,
        };

        object? result = ((IValueConverter)converter).Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void ConvertSupportsAllNumericTypes()
    {
        var converter = new OutOfRangeConverter
        {
            MinValue = 0,
            MaxValue = 100,
            IncludeEquals = true,
            True = "out of range",
            False = "in range",
        };
        IValueConverter valueConverter = converter;

        object[] numericValues =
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

        foreach (object numericValue in numericValues)
        {
            Assert.AreEqual(
                "in range",
                valueConverter.Convert(numericValue, typeof(string), null, CultureInfo.InvariantCulture),
                $"Failed for {numericValue.GetType().Name}.");
        }
    }

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("5")]
    [DataRow(true)]
    [DataRow('5')]
    public void ConvertThrowsArgumentExceptionForInvalidNumberTypes(object? value)
    {
        var converter = new OutOfRangeConverter { MinValue = 0, MaxValue = 10 };

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert(value!, typeof(bool), null, CultureInfo.InvariantCulture));

        Assert.AreEqual("invalid number type", exception.Message);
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

        object? result = ((IValueConverter)converter).Convert(
            5,
            typeof(DateTime),
            new object(),
            CultureInfo.GetCultureInfo("ja-JP"));

        Assert.AreEqual("no", result);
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
}
