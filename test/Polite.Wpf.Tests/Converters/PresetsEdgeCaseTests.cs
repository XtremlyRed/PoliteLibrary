using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class ConvertersPresetsEdgeCaseTests
{
    [TestMethod]
    public void PresetsExposeExpectedTrueAndFalseValues()
    {
        Assert.AreEqual(false, Converters.BooleanReverse.True);
        Assert.AreEqual(true, Converters.BooleanReverse.False);
        Assert.AreEqual(Visibility.Visible, Converters.BooleanToVisibility.True);
        Assert.AreEqual(Visibility.Collapsed, Converters.BooleanToVisibility.False);
        Assert.AreEqual(Visibility.Collapsed, Converters.BooleanToVisibilityReverse.True);
        Assert.AreEqual(Visibility.Visible, Converters.BooleanToVisibilityReverse.False);
        Assert.AreEqual(true, Converters.IsNull.True);
        Assert.AreEqual(false, Converters.IsNull.False);
        Assert.AreEqual(true, Converters.IsNotNull.True);
        Assert.AreEqual(false, Converters.IsNotNull.False);
        Assert.AreEqual(true, Converters.IsNullOrEmpty.True);
        Assert.AreEqual(false, Converters.IsNullOrEmpty.False);
        Assert.AreEqual(true, Converters.IsNotNullOrEmpty.True);
        Assert.AreEqual(false, Converters.IsNotNullOrEmpty.False);
        Assert.AreEqual(true, Converters.IsNullOrWhiteSpace.True);
        Assert.AreEqual(false, Converters.IsNullOrWhiteSpace.False);
        Assert.AreEqual(true, Converters.IsNotNullOrWhiteSpace.True);
        Assert.AreEqual(false, Converters.IsNotNullOrWhiteSpace.False);
        Assert.AreEqual(Visibility.Visible, Converters.IsNullToVisibility.True);
        Assert.AreEqual(Visibility.Collapsed, Converters.IsNullToVisibility.False);
        Assert.AreEqual(Visibility.Visible, Converters.IsNotNullToVisibility.True);
        Assert.AreEqual(Visibility.Collapsed, Converters.IsNotNullToVisibility.False);
        Assert.AreEqual(Visibility.Visible, Converters.IsNullOrEmptyToVisibility.True);
        Assert.AreEqual(Visibility.Collapsed, Converters.IsNullOrEmptyToVisibility.False);
        Assert.AreEqual(Visibility.Visible, Converters.IsNotNullOrEmptyToVisibility.True);
        Assert.AreEqual(Visibility.Collapsed, Converters.IsNotNullOrEmptyToVisibility.False);
        Assert.AreEqual(Visibility.Visible, Converters.IsNullOrWhiteSpaceToVisibility.True);
        Assert.AreEqual(Visibility.Collapsed, Converters.IsNullOrWhiteSpaceToVisibility.False);
        Assert.AreEqual(Visibility.Visible, Converters.IsNotNullOrWhiteSpaceToVisibility.True);
        Assert.AreEqual(Visibility.Collapsed, Converters.IsNotNullOrWhiteSpaceToVisibility.False);
    }

    [TestMethod]
    public void PublicPresetFieldsExposeDistinctConverterInstances()
    {
        FieldInfo[] fields = typeof(Converters).GetFields(BindingFlags.Public | BindingFlags.Static);

        Assert.IsTrue(fields.Length > 0);
        var instances = new List<object>();
        foreach (FieldInfo field in fields)
        {
            object? value = field.GetValue(null);

            Assert.IsNotNull(value, $"{field.Name} must be initialized.");
            Assert.IsTrue(
                value is IValueConverter || value is LengthConverter,
                $"{field.Name} must expose a converter instance.");
            instances.Add(value);
        }

        Assert.AreEqual(fields.Length, instances.Distinct().Count(), "Each preset must expose its own instance.");
    }

    [TestMethod]
    public void PresetsDoNotSupportConvertBack()
    {
        IValueConverter[] converters =
        {
            Converters.BooleanReverse,
            Converters.BooleanToVisibility,
            Converters.BooleanToVisibilityReverse,
            Converters.GetEnumDescription,
            Converters.GetEnumDisplayName,
            Converters.StringToColor,
            Converters.StringToBrush,
            Converters.IsNullOrEmpty,
            Converters.IsNotNullOrEmpty,
            Converters.IsNullOrWhiteSpace,
            Converters.IsNotNullOrWhiteSpace,
            Converters.IsNull,
            Converters.IsNotNull,
            Converters.IsNullOrEmptyToVisibility,
            Converters.IsNotNullOrEmptyToVisibility,
            Converters.IsNullOrWhiteSpaceToVisibility,
            Converters.IsNotNullOrWhiteSpaceToVisibility,
            Converters.IsNullToVisibility,
            Converters.IsNotNullToVisibility,
            Converters.EqualToVisibility,
            Converters.NotEqualToVisibility,
            Converters.GreaterThanToVisibility,
            Converters.GreaterThanOrEqualToVisibility,
            Converters.LessThanToVisibility,
            Converters.LessThanOrEqualToVisibility,
        };

        foreach (IValueConverter converter in converters)
        {
            Assert.ThrowsExactly<NotSupportedException>(
                () => converter.ConvertBack("value", typeof(object), null, CultureInfo.InvariantCulture),
                $"Expected ConvertBack to throw for {converter.GetType().Name}.");
        }
    }

    [TestMethod]
    public void MarkupExtensionPresetsProvideThemselves()
    {
        MarkupExtension[] extensions =
        {
            Converters.BooleanReverse,
            Converters.BooleanToVisibility,
            Converters.IsNull,
            Converters.IsNotNull,
            Converters.IsNullOrEmpty,
            Converters.EqualToVisibility,
        };

        foreach (MarkupExtension extension in extensions)
        {
            Assert.AreSame(extension, extension.ProvideValue(null!));
        }
    }

    [TestMethod]
    public void BooleanPresetsTreatNullInputAsFalse()
    {
        Assert.AreEqual(true, ((IValueConverter)Converters.BooleanReverse).Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, ((IValueConverter)Converters.BooleanToVisibility).Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Visible, ((IValueConverter)Converters.BooleanToVisibilityReverse).Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void CompareToVisibilityPresetsCollapseNullInput()
    {
        IValueConverter[] converters =
        {
            Converters.EqualToVisibility,
            Converters.NotEqualToVisibility,
            Converters.GreaterThanToVisibility,
            Converters.GreaterThanOrEqualToVisibility,
            Converters.LessThanToVisibility,
            Converters.LessThanOrEqualToVisibility,
        };

        foreach (IValueConverter converter in converters)
        {
            Assert.AreEqual(
                Visibility.Collapsed,
                converter.Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture),
                $"Expected Collapsed for null input on {converter.GetType().Name}.");
        }
    }

    [TestMethod]
    public void MediaPresetsExposeNullFallbackDefaults()
    {
        Assert.IsNull(Converters.StringToColor.Null);
        Assert.IsNull(Converters.StringToBrush.Null);
    }

    [TestMethod]
    public void GetLengthPresetParsesLengthStrings()
    {
        LengthConverter converter = Converters.GetLength;

        Assert.AreEqual(42d, converter.ConvertFrom(null, CultureInfo.InvariantCulture, "42px"));
        Assert.AreEqual(96d, converter.ConvertFrom(null, CultureInfo.InvariantCulture, "1in"));
        Assert.AreEqual(10d, converter.ConvertFrom(null, CultureInfo.InvariantCulture, "10"));
    }
}
