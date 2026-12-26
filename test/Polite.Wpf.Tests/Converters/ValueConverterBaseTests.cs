using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class ValueConverterBaseTests
{
    [TestMethod]
    public void ConvertInvokesTypedConversionAndForwardsAllArguments()
    {
        var converter = new RecordingConverter { Result = "converted" };
        var culture = CultureInfo.GetCultureInfo("fr-FR");

        object? result = ((IValueConverter)converter).Convert(42, typeof(string), "parameter", culture);

        Assert.AreEqual("converted", result);
        Assert.AreEqual(42, converter.ReceivedValue);
        Assert.AreSame(typeof(string), converter.ReceivedTargetType);
        Assert.AreEqual("parameter", converter.ReceivedParameter);
        Assert.AreSame(culture, converter.ReceivedCulture);
    }

    [TestMethod]
    public void ConvertMapsNullValueAndParameterToDefaultValues()
    {
        var converter = new RecordingConverter { Result = "converted" };

        object? result = ((IValueConverter)converter).Convert(null, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("converted", result);
        Assert.AreEqual(0, converter.ReceivedValue);
        Assert.IsNull(converter.ReceivedParameter);
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionForWrongValueType()
    {
        var converter = new RecordingConverter();

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert("not an integer", typeof(string), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, "current value type is not System.Int32");
    }

    [TestMethod]
    public void ConvertThrowsArgumentExceptionForWrongParameterType()
    {
        var converter = new RecordingConverter();

        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(
            () => ((IValueConverter)converter).Convert(1, typeof(string), 123, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, "current parameter value type is not System.String");
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedExceptionByDefault()
    {
        var converter = new RecordingConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack(1, typeof(int), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertBackCanBeOverridden()
    {
        var converter = new BidirectionalConverter();
        IValueConverter valueConverter = converter;

        Assert.AreEqual(7, valueConverter.Convert(7, typeof(int), "ignored", CultureInfo.InvariantCulture));
        Assert.AreEqual(8, valueConverter.ConvertBack(8, typeof(int), "ignored", CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new RecordingConverter();

        object providedValue = converter.ProvideValue(new EmptyServiceProvider());

        Assert.AreSame(converter, providedValue);
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstanceWhenServiceProviderIsNull()
    {
        var converter = new RecordingConverter();

        object providedValue = converter.ProvideValue(null!);

        Assert.AreSame(converter, providedValue);
    }

    private sealed class RecordingConverter : ValueConverterBase<int, string>
    {
        public int ReceivedValue { get; private set; }
        public Type? ReceivedTargetType { get; private set; }
        public string? ReceivedParameter { get; private set; }
        public CultureInfo? ReceivedCulture { get; private set; }
        public object? Result { get; set; }

        protected override object? Convert(int value, Type targetType, string? parameter, CultureInfo culture)
        {
            ReceivedValue = value;
            ReceivedTargetType = targetType;
            ReceivedParameter = parameter;
            ReceivedCulture = culture;
            return Result;
        }
    }

    private sealed class BidirectionalConverter : ValueConverterBase<int, string>
    {
        protected override object? Convert(int value, Type targetType, string? parameter, CultureInfo culture)
        {
            return value;
        }

        protected override object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value;
        }
    }
}

[TestClass]
public sealed class TrueFalseConverterTests
{
    [TestMethod]
    public void TrueAndFalsePropertiesDefaultToNullAndCanBeSet()
    {
        var converter = new IntTrueFalseConverter();

        Assert.IsNull(converter.True);
        Assert.IsNull(converter.False);

        converter.True = "true value";
        converter.False = "false value";

        Assert.AreEqual("true value", converter.True);
        Assert.AreEqual("false value", converter.False);
    }

    [TestMethod]
    public void ConvertUsesConfiguredTrueAndFalseValues()
    {
        var converter = new IntTrueFalseConverter { True = "zero", False = "nonzero" };
        IValueConverter valueConverter = converter;

        Assert.AreEqual("zero", valueConverter.Convert(0, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("nonzero", valueConverter.Convert(1, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("zero", valueConverter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        var converter = new IntTrueFalseConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack(0, typeof(int), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new IntTrueFalseConverter();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    private sealed class IntTrueFalseConverter : TrueFalseConverter<int>
    {
        protected override object? Convert(int value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value == 0 ? True : False;
        }
    }
}
