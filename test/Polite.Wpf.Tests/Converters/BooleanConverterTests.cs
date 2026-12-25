using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class BooleanConverterTests
{
    [TestMethod]
    public void ConvertReturnsTrueValueForTrueInput()
    {
        var converter = new BooleanConverter { True = "yes", False = "no" };

        object? result = ((IValueConverter)converter).Convert(true, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("yes", result);
    }

    [TestMethod]
    public void ConvertReturnsFalseValueForFalseInput()
    {
        var converter = new BooleanConverter { True = "yes", False = "no" };

        object? result = ((IValueConverter)converter).Convert(false, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("no", result);
    }

    [TestMethod]
    public void ConvertMapsNullInputToDefaultBooleanFalse()
    {
        var converter = new BooleanConverter { True = "yes", False = "no" };

        object? result = ((IValueConverter)converter).Convert(null, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("no", result);
    }

    [TestMethod]
    public void ConvertReturnsNullWhenConfiguredValuesAreNotSet()
    {
        var converter = new BooleanConverter();
        IValueConverter valueConverter = converter;

        Assert.IsNull(converter.True);
        Assert.IsNull(converter.False);
        Assert.IsNull(valueConverter.Convert(true, typeof(object), null, CultureInfo.InvariantCulture));
        Assert.IsNull(valueConverter.Convert(false, typeof(object), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        var converter = new BooleanConverter { True = 1, False = 0 };
        var culture = CultureInfo.GetCultureInfo("ja-JP");

        object? result = ((IValueConverter)converter).Convert(true, typeof(DateTime), new object(), culture);

        Assert.AreEqual(1, result);
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionForNonBooleanInput()
    {
        var converter = new BooleanConverter { True = true, False = false };

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert("true", typeof(bool), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, "current value type is not System.Boolean");
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        var converter = new BooleanConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack(true, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new BooleanConverter();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }
}
