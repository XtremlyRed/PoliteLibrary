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
    public void ValueTypeTargetIsConvertedAndCached()
    {
        var converter = new IntMediaConverter();
        const string key = "424242";

        Assert.AreEqual(424242, converter.Convert(key, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(424242, converter.Convert(key, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(1, converter.CallCount);
        Assert.AreEqual(7, converter.Convert(7, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(1, converter.CallCount);
        Assert.AreEqual(-1, converter.Convert(null, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(-1, converter.Convert(new object(), typeof(int), null, CultureInfo.InvariantCulture));
        Assert.ThrowsExactly<FormatException>(
            () => converter.Convert("not-an-int", typeof(int), null, CultureInfo.InvariantCulture));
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
        var first = new BrushConverter { Null = Brushes.Red };
        var second = new BrushConverter { Null = Brushes.Blue };
        var third = new BrushConverter();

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
    public void BrushConverterSupportsHexAndNamedFormats()
    {
        IValueConverter converter = new BrushConverter();

        AssertBrushColor(converter, "red", Colors.Red);
        AssertBrushColor(converter, "#FF00FF00", Color.FromArgb(0xFF, 0x00, 0xFF, 0x00));
        AssertBrushColor(converter, "#F00", Colors.Red);
        AssertBrushColor(converter, "#80FF0000", Color.FromArgb(0x80, 0xFF, 0x00, 0x00));
        AssertBrushColor(converter, "Transparent", Colors.Transparent);
    }

    [TestMethod]
    public void BrushConverterReturnsSameCachedInstanceForRepeatedInput()
    {
        IValueConverter converter = new BrushConverter();
        string key = "#" + Guid.NewGuid().ToString("N").Substring(0, 6);

        object? first = converter.Convert(key, typeof(Brush), null, CultureInfo.InvariantCulture);
        object? second = converter.Convert(key, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.IsTrue(first is SolidColorBrush);
        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void ColorConverterSupportsHexAndNamedFormats()
    {
        IValueConverter converter = new ColorConverter();

        Assert.AreEqual(Colors.Red, converter.Convert("red", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromRgb(255, 0, 0), converter.Convert("#FF0000", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromArgb(0x80, 0xFF, 0, 0), converter.Convert("#80FF0000", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Colors.Red, converter.Convert("#F00", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromArgb(0x88, 0xFF, 0, 0), converter.Convert("#8F00", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Color.FromRgb(0, 255, 0), converter.Convert("#00FF00", typeof(Color), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Colors.Transparent, converter.Convert("Transparent", typeof(Color), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ColorConverterReturnsSameCachedValueForRepeatedInput()
    {
        IValueConverter converter = new ColorConverter();
        string key = "#" + Guid.NewGuid().ToString("N").Substring(0, 6);

        object? first = converter.Convert(key, typeof(Color), null, CultureInfo.InvariantCulture);
        object? second = converter.Convert(key, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.IsTrue(first is Color);
        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void MarkupExtensionProvideValueReturnsSameConfiguredConverterInstance()
    {
        var brush = new BrushConverter { Null = Brushes.Transparent };
        var color = new ColorConverter { Null = Colors.Black };

        Assert.AreSame(brush, brush.ProvideValue(null!));
        Assert.AreSame(brush, brush.ProvideValue(new EmptyServiceProvider()));
        Assert.AreSame(color, color.ProvideValue(null!));
        Assert.AreSame(color, color.ProvideValue(new EmptyServiceProvider()));
        Assert.AreSame(Brushes.Transparent, brush.Null);
        Assert.AreEqual(Colors.Black, color.Null);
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

    private sealed class FailingOnceMediaConverter : MediaConverter<string>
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

    private sealed class FirstSharingMediaConverter : MediaConverter<string>
    {
        protected override string ConvertFrom(string from) => from + "-first";
    }

    private sealed class SecondSharingMediaConverter : MediaConverter<string>
    {
        public int CallCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            CallCount++;
            return from + "-second";
        }
    }

    private sealed class IntMediaConverter : MediaConverter<int>
    {
        public IntMediaConverter()
        {
            Null = -1;
        }

        public int CallCount { get; private set; }

        protected override int ConvertFrom(string from)
        {
            CallCount++;
            return int.Parse(from, CultureInfo.InvariantCulture);
        }
    }

    private sealed class NullReturningMediaConverter : MediaConverter<string>
    {
        public int CallCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            CallCount++;
            return null!;
        }
    }

    private sealed class RecordingMediaConverter : MediaConverter<string>
    {
        public int CallCount { get; private set; }

        protected override string ConvertFrom(string from)
        {
            CallCount++;
            return from + "-converted";
        }
    }
}
