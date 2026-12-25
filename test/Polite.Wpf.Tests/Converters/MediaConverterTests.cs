using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class MediaConverterTests
{
    [TestMethod]
    public void ConvertReturnsCachedValueAndCallsConvertFromOnce()
    {
        var converter = new RecordingMediaConverter();
        var key = "key-" + Guid.NewGuid().ToString("N");

        object first = converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture);
        object second = converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(key + "-converted", first);
        Assert.AreEqual(first, second);
        Assert.AreEqual(1, converter.ConversionCount);
    }

    [TestMethod]
    public void ConvertReturnsNullPropertyForNullInput()
    {
        var converter = new RecordingMediaConverter { Null = "null fallback" };

        object result = converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("null fallback", result);
    }

    [TestMethod]
    public void ConvertReturnsNullPropertyForWrongInputType()
    {
        var converter = new RecordingMediaConverter { Null = "null fallback" };

        object result = converter.Convert(42, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("null fallback", result);
    }

    [TestMethod]
    public void ConvertReturnsNullWhenNullPropertyIsNotSet()
    {
        var converter = new RecordingMediaConverter();

        object result = converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        var converter = new RecordingMediaConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack("value", typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void BrushStringConverterConvertsValidBrushString()
    {
        var converter = new BrushStringConverter();

        object result = converter.Convert("Red", typeof(Brush), null, CultureInfo.InvariantCulture);

        var brush = result as SolidColorBrush;
        Assert.IsNotNull(brush);
        Assert.AreEqual(Colors.Red, brush.Color);
    }

    [TestMethod]
    public void BrushStringConverterReturnsNullFallbackForInvalidInputType()
    {
        var converter = new BrushStringConverter { Null = Brushes.Transparent };

        object result = converter.Convert(123, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.AreSame(Brushes.Transparent, result);
    }

    [TestMethod]
    public void BrushStringConverterReturnsNullFallbackForNullInput()
    {
        var converter = new BrushStringConverter { Null = Brushes.Transparent };

        object result = converter.Convert(null, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.AreSame(Brushes.Transparent, result);
    }

    [TestMethod]
    public void BrushStringConverterThrowsFormatExceptionForInvalidBrushString()
    {
        var converter = new BrushStringConverter();

        Assert.ThrowsExactly<FormatException>(
            () => converter.Convert("not-a-brush", typeof(Brush), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void BrushStringConverterExtensionProvidesConverter()
    {
        var extension = new BrushStringConverterExtension();

        object result = extension.ProvideValue(new EmptyServiceProvider());

        Assert.IsInstanceOfType<BrushStringConverter>(result);
    }

    [TestMethod]
    public void ColorStringConverterConvertsValidColorString()
    {
        var converter = new ColorStringConverter();

        object result = converter.Convert("Blue", typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(Colors.Blue, result);
    }

    [TestMethod]
    public void ColorStringConverterReturnsNullFallbackForInvalidInputType()
    {
        var converter = new ColorStringConverter { Null = Colors.Green };

        object result = converter.Convert(123, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(Colors.Green, result);
    }

    [TestMethod]
    public void ColorStringConverterReturnsNullFallbackForNullInput()
    {
        var converter = new ColorStringConverter { Null = Colors.Green };

        object result = converter.Convert(null, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(Colors.Green, result);
    }

    [TestMethod]
    public void ColorStringConverterThrowsFormatExceptionForInvalidColorString()
    {
        var converter = new ColorStringConverter();

        Assert.ThrowsExactly<FormatException>(
            () => converter.Convert("not-a-color", typeof(Color), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ColorStringConverterExtensionProvidesConverter()
    {
        var extension = new ColorStringConverterExtension();

        object result = extension.ProvideValue(new EmptyServiceProvider());

        Assert.IsInstanceOfType<ColorStringConverter>(result);
    }

    private sealed class RecordingMediaConverter : MediaConverter<string, string>
    {
        public int ConversionCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            ConversionCount++;
            return from + "-converted";
        }
    }
}
