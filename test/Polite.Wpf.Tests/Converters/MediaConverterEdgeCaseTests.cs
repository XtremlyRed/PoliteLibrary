using System.Collections.Concurrent;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class MediaConverterEdgeCaseTests
{
    [TestMethod]
    public void ConversionFailureIsNotCached()
    {
        var converter = new FailingOnceMediaConverter();
        string key = "fail-" + Guid.NewGuid().ToString("N");

        Assert.ThrowsExactly<InvalidOperationException>(
            () => converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture));

        object? result = converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(key + "-ok", result);
        Assert.AreEqual(2, converter.CallCount);
    }

    [TestMethod]
    public void CacheIsSharedAcrossDerivedConverterTypes()
    {
        string key = "shared-" + Guid.NewGuid().ToString("N");
        var first = new FirstSharingMediaConverter();
        var second = new SecondSharingMediaConverter();

        Assert.AreEqual(key + "-first", first.Convert(key, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(key + "-first", second.Convert(key, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(0, second.CallCount);
    }

    [TestMethod]
    public void ValueTypeSourceIsConvertedAndCached()
    {
        var converter = new IntMediaConverter();
        const int key = 424242;

        Assert.AreEqual("value-424242", converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("value-424242", converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(1, converter.CallCount);
        Assert.AreEqual("fallback", converter.Convert("not-an-int", typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("fallback", converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullConversionResultIsCached()
    {
        var converter = new NullReturningMediaConverter();
        string key = "null-" + Guid.NewGuid().ToString("N");

        object? first = converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture);
        object? second = converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.IsNull(first);
        Assert.IsNull(second);
        Assert.AreEqual(1, converter.CallCount);
    }

    [TestMethod]
    public void NullFallbackIsPerInstance()
    {
        var first = new BrushStringConverter { Null = Brushes.Red };
        var second = new BrushStringConverter { Null = Brushes.Blue };
        var third = new BrushStringConverter();

        Assert.AreSame(Brushes.Red, first.Convert(null, typeof(Brush), null, CultureInfo.InvariantCulture));
        Assert.AreSame(Brushes.Blue, second.Convert(null, typeof(Brush), null, CultureInfo.InvariantCulture));
        Assert.IsNull(third.Convert(null, typeof(Brush), null, CultureInfo.InvariantCulture));
        Assert.AreSame(Brushes.Red, first.Convert(123, typeof(Brush), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        var converter = new RecordingMediaConverter();
        string key = "ignore-" + Guid.NewGuid().ToString("N");

        object? result = converter.Convert(key, typeof(int), new object(), CultureInfo.GetCultureInfo("de-DE"));

        Assert.AreEqual(key + "-converted", result);
        Assert.AreEqual(1, converter.CallCount);
    }

    [TestMethod]
    public void BrushStringConverterSupportsHexAndNamedFormats()
    {
        IValueConverter converter = new BrushStringConverter();

        AssertBrushColor(converter, "red", Colors.Red);
        AssertBrushColor(converter, "#FF00FF00", Color.FromArgb(0xFF, 0x00, 0xFF, 0x00));
        AssertBrushColor(converter, "#F00", Colors.Red);
        AssertBrushColor(converter, "#80FF0000", Color.FromArgb(0x80, 0xFF, 0x00, 0x00));
        AssertBrushColor(converter, "Transparent", Colors.Transparent);
    }

    [TestMethod]
    public void BrushStringConverterReturnsSameCachedInstanceForRepeatedInput()
    {
        IValueConverter converter = new BrushStringConverter();
        string key = "#" + Guid.NewGuid().ToString("N").Substring(0, 6);

        object? first = converter.Convert(key, typeof(Brush), null, CultureInfo.InvariantCulture);
        object? second = converter.Convert(key, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.IsTrue(first is SolidColorBrush);
        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void ColorStringConverterSupportsHexAndNamedFormats()
    {
        IValueConverter converter = new ColorStringConverter();

        Assert.AreEqual(Colors.Red, converter.Convert("red", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromRgb(255, 0, 0), converter.Convert("#FF0000", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromArgb(0x80, 0xFF, 0, 0), converter.Convert("#80FF0000", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Colors.Red, converter.Convert("#F00", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromArgb(0x88, 0xFF, 0, 0), converter.Convert("#8F00", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromRgb(0, 255, 0), converter.Convert("#00FF00", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Colors.Transparent, converter.Convert("Transparent", typeof(Color), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ColorStringConverterReturnsSameCachedValueForRepeatedInput()
    {
        IValueConverter converter = new ColorStringConverter();
        string key = "#" + Guid.NewGuid().ToString("N").Substring(0, 6);

        object? first = converter.Convert(key, typeof(Color), null, CultureInfo.InvariantCulture);
        object? second = converter.Convert(key, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.IsTrue(first is Color);
        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void MarkupExtensionsCreateNewConvertersAndIgnoreServiceProvider()
    {
        var brushExtension = new BrushStringConverterExtension();
        var colorExtension = new ColorStringConverterExtension();

        object firstBrush = brushExtension.ProvideValue(null!);
        object secondBrush = brushExtension.ProvideValue(null!);
        object firstColor = colorExtension.ProvideValue(null!);
        object secondColor = colorExtension.ProvideValue(null!);

        Assert.IsTrue(firstBrush is BrushStringConverter);
        Assert.IsTrue(secondBrush is BrushStringConverter);
        Assert.AreNotSame(firstBrush, secondBrush);
        Assert.IsTrue(firstColor is ColorStringConverter);
        Assert.IsTrue(secondColor is ColorStringConverter);
        Assert.AreNotSame(firstColor, secondColor);
        Assert.IsNull(((BrushStringConverter)firstBrush).Null);
        Assert.IsNull(((ColorStringConverter)firstColor).Null);
    }

    [TestMethod]
    public void ConvertIsThreadSafeForConcurrentKeys()
    {
        var converter = new RecordingMediaConverter();
        string[] keys = Enumerable.Range(0, 64)
            .Select(index => "concurrent-" + Guid.NewGuid().ToString("N") + "-" + index)
            .ToArray();
        var errors = new ConcurrentBag<Exception>();

        Parallel.ForEach(keys, key =>
        {
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    Assert.AreEqual(
                        key + "-converted",
                        converter.Convert(key, typeof(string), null, CultureInfo.InvariantCulture));
                }
            }
            catch (Exception exception)
            {
                errors.Add(exception);
            }
        });

        Assert.AreEqual(
            0,
            errors.Count,
            string.Join(Environment.NewLine, errors.Select(error => error.ToString())));
    }

    private static void AssertBrushColor(IValueConverter converter, string text, Color expected)
    {
        object? result = converter.Convert(text, typeof(Brush), null, CultureInfo.InvariantCulture);
        var brush = result as SolidColorBrush;
        Assert.IsNotNull(brush, $"Expected SolidColorBrush for '{text}'.");
        Assert.AreEqual(expected, brush.Color, $"Unexpected color for '{text}'.");
    }

    private sealed class FailingOnceMediaConverter : MediaConverter<string, string>
    {
        public int CallCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            CallCount++;
            if (CallCount == 1)
            {
                throw new InvalidOperationException("first conversion fails");
            }

            return from + "-ok";
        }
    }

    private sealed class FirstSharingMediaConverter : MediaConverter<string, string>
    {
        protected override string ConvertFrom(string from) => from + "-first";
    }

    private sealed class SecondSharingMediaConverter : MediaConverter<string, string>
    {
        public int CallCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            CallCount++;
            return from + "-second";
        }
    }

    private sealed class IntMediaConverter : MediaConverter<int, string>
    {
        public IntMediaConverter()
        {
            Null = "fallback";
        }

        public int CallCount { get; private set; }

        protected override string ConvertFrom(int from)
        {
            CallCount++;
            return "value-" + from;
        }
    }

    private sealed class NullReturningMediaConverter : MediaConverter<string, string>
    {
        public int CallCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            CallCount++;
            return null!;
        }
    }

    private sealed class RecordingMediaConverter : MediaConverter<string, string>
    {
        public int CallCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            CallCount++;
            return from + "-converted";
        }
    }
}
