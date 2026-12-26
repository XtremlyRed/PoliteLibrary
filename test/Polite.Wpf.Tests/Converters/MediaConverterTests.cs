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
    public void BrushConverterConvertsValidBrushString()
    {
        var converter = new BrushConverter();

        object result = converter.Convert("Red", typeof(Brush), null, CultureInfo.InvariantCulture);

        var brush = result as SolidColorBrush;
        Assert.IsNotNull(brush);
        Assert.AreEqual(Colors.Red, brush.Color);
    }

    [TestMethod]
    public void BrushConverterReturnsExistingBrushWithoutConverting()
    {
        var converter = new BrushConverter();
        var brush = new SolidColorBrush(Colors.Orange);

        object result = converter.Convert(brush, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.AreSame(brush, result);
    }

    [TestMethod]
    public void BrushConverterReturnsNullFallbackForInvalidInputType()
    {
        var converter = new BrushConverter { Null = Brushes.Transparent };

        object result = converter.Convert(123, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.AreSame(Brushes.Transparent, result);
    }

    [TestMethod]
    public void BrushConverterReturnsNullFallbackForNullInput()
    {
        var converter = new BrushConverter { Null = Brushes.Transparent };

        object result = converter.Convert(null, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.AreSame(Brushes.Transparent, result);
    }

    [TestMethod]
    public void BrushConverterThrowsFormatExceptionForInvalidBrushString()
    {
        var converter = new BrushConverter();

        Assert.ThrowsExactly<FormatException>(
            () => converter.Convert("not-a-brush", typeof(Brush), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void BrushConverterProvidesItselfAsMarkupExtension()
    {
        var converter = new BrushConverter();

        object result = converter.ProvideValue(new EmptyServiceProvider());

        Assert.AreSame(converter, result);
    }

    [TestMethod]
    public void ColorConverterConvertsValidColorString()
    {
        var converter = new ColorConverter();

        object result = converter.Convert("Blue", typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(Colors.Blue, result);
    }

    [TestMethod]
    public void ColorConverterReturnsExistingColorWithoutConverting()
    {
        var converter = new ColorConverter();

        object result = converter.Convert(Colors.Orange, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(Colors.Orange, result);
    }

    [TestMethod]
    public void ColorConverterReturnsNullFallbackForInvalidInputType()
    {
        var converter = new ColorConverter { Null = Colors.Green };

        object result = converter.Convert(123, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(Colors.Green, result);
    }

    [TestMethod]
    public void ColorConverterReturnsNullFallbackForNullInput()
    {
        var converter = new ColorConverter { Null = Colors.Green };

        object result = converter.Convert(null, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(Colors.Green, result);
    }

    [TestMethod]
    public void ColorConverterThrowsFormatExceptionForInvalidColorString()
    {
        var converter = new ColorConverter();

        Assert.ThrowsExactly<FormatException>(
            () => converter.Convert("not-a-color", typeof(Color), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ColorConverterProvidesItselfAsMarkupExtension()
    {
        var converter = new ColorConverter();

        object result = converter.ProvideValue(new EmptyServiceProvider());

        Assert.AreSame(converter, result);
    }

    private sealed class RecordingMediaConverter : MediaConverter<string>
    {
        public int ConversionCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            ConversionCount++;
            return from + "-converted";
        }
    }
}
