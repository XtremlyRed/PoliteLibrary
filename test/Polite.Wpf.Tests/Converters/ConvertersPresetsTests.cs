using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class ConvertersPresetsTests
{
    [TestMethod]
    public void BooleanReverseReversesBooleanValues()
    {
        IValueConverter converter = Converters.BooleanReverse;

        Assert.AreEqual(false, converter.Convert(true, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, converter.Convert(false, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void BooleanToVisibilityPresetsMapBooleanToVisibility()
    {
        IValueConverter converter = Converters.BooleanToVisibility;
        IValueConverter reverse = Converters.BooleanToVisibilityReverse;

        Assert.AreEqual(Visibility.Visible, converter.Convert(true, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, converter.Convert(false, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, reverse.Convert(true, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Visible, reverse.Convert(false, typeof(Visibility), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullPresetsMapNullStateToBoolean()
    {
        IValueConverter isNull = Converters.IsNull;
        IValueConverter isNotNull = Converters.IsNotNull;

        Assert.AreEqual(true, isNull.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isNull.Convert("value", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isNotNull.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, isNotNull.Convert("value", typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void EmptyCollectionPresetsMapEmptyStateToBoolean()
    {
        IValueConverter isEmpty = Converters.IsNullOrEmpty;
        IValueConverter isNotEmpty = Converters.IsNotNullOrEmpty;

        Assert.AreEqual(true, isEmpty.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, isEmpty.Convert(Array.Empty<int>(), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isEmpty.Convert(new[] { 1 }, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isNotEmpty.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isNotEmpty.Convert(Array.Empty<int>(), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, isNotEmpty.Convert(new[] { 1 }, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void WhiteSpacePresetsMapWhiteSpaceStateToBoolean()
    {
        IValueConverter isWhiteSpace = Converters.IsNullOrWhiteSpace;
        IValueConverter isNotWhiteSpace = Converters.IsNotNullOrWhiteSpace;

        Assert.AreEqual(true, isWhiteSpace.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, isWhiteSpace.Convert("   ", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isWhiteSpace.Convert("text", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isNotWhiteSpace.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(false, isNotWhiteSpace.Convert("   ", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(true, isNotWhiteSpace.Convert("text", typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void NullToVisibilityPresetsMapNullStateToVisibility()
    {
        IValueConverter isNull = Converters.IsNullToVisibility;
        IValueConverter isNotNull = Converters.IsNotNullToVisibility;

        Assert.AreEqual(Visibility.Visible, isNull.Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, isNull.Convert("value", typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, isNotNull.Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Visible, isNotNull.Convert("value", typeof(Visibility), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void EmptyCollectionToVisibilityPresetsMapEmptyStateToVisibility()
    {
        IValueConverter isEmpty = Converters.IsNullOrEmptyToVisibility;
        IValueConverter isNotEmpty = Converters.IsNotNullOrEmptyToVisibility;

        Assert.AreEqual(Visibility.Visible, isEmpty.Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Visible, isEmpty.Convert(Array.Empty<int>(), typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, isEmpty.Convert(new[] { 1 }, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, isNotEmpty.Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, isNotEmpty.Convert(Array.Empty<int>(), typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Visible, isNotEmpty.Convert(new[] { 1 }, typeof(Visibility), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void WhiteSpaceToVisibilityPresetsMapWhiteSpaceStateToVisibility()
    {
        IValueConverter isWhiteSpace = Converters.IsNullOrWhiteSpaceToVisibility;
        IValueConverter isNotWhiteSpace = Converters.IsNotNullOrWhiteSpaceToVisibility;

        Assert.AreEqual(Visibility.Visible, isWhiteSpace.Convert("   ", typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, isWhiteSpace.Convert("text", typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Collapsed, isNotWhiteSpace.Convert("   ", typeof(Visibility), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(Visibility.Visible, isNotWhiteSpace.Convert("text", typeof(Visibility), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    [DoNotParallelize]
    public void CompareToVisibilityPresetsMapComparisonResultToVisibility()
    {
        try
        {
            Converters.EqualToVisibility.Input = 5;
            Converters.NotEqualToVisibility.Input = 5;
            Converters.GreaterThanToVisibility.Input = 5;
            Converters.GreaterThanOrEqualToVisibility.Input = 5;
            Converters.LessThanToVisibility.Input = 5;
            Converters.LessThanOrEqualToVisibility.Input = 5;

            IValueConverter equal = Converters.EqualToVisibility;
            IValueConverter notEqual = Converters.NotEqualToVisibility;
            IValueConverter greaterThan = Converters.GreaterThanToVisibility;
            IValueConverter greaterThanOrEqual = Converters.GreaterThanOrEqualToVisibility;
            IValueConverter lessThan = Converters.LessThanToVisibility;
            IValueConverter lessThanOrEqual = Converters.LessThanOrEqualToVisibility;

            Assert.AreEqual(Visibility.Visible, equal.Convert(5, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Collapsed, equal.Convert(6, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Collapsed, notEqual.Convert(5, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Visible, notEqual.Convert(6, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Visible, greaterThan.Convert(6, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Collapsed, greaterThan.Convert(5, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Visible, greaterThanOrEqual.Convert(5, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Collapsed, greaterThanOrEqual.Convert(4, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Visible, lessThan.Convert(4, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Collapsed, lessThan.Convert(5, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Visible, lessThanOrEqual.Convert(5, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Collapsed, lessThanOrEqual.Convert(6, typeof(Visibility), null, CultureInfo.InvariantCulture));
        }
        finally
        {
            Converters.EqualToVisibility.Input = null;
            Converters.NotEqualToVisibility.Input = null;
            Converters.GreaterThanToVisibility.Input = null;
            Converters.GreaterThanOrEqualToVisibility.Input = null;
            Converters.LessThanToVisibility.Input = null;
            Converters.LessThanOrEqualToVisibility.Input = null;
        }
    }

    [TestMethod]
    public void EnumPresetsUseDescriptionsAndDisplayNames()
    {
        IValueConverter descriptionConverter = Converters.GetEnumDescription;
        IValueConverter displayNameConverter = Converters.GetEnumDisplayName;

        Assert.AreEqual(
            "Preset description",
            descriptionConverter.Convert(PresetEnum.First, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Second",
            descriptionConverter.Convert(PresetEnum.Second, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Preset display name",
            displayNameConverter.Convert(PresetEnum.First, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Second",
            displayNameConverter.Convert(PresetEnum.Second, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void StringToColorAndBrushPresetsConvertValidStrings()
    {
        Assert.AreEqual(Colors.Red, Converters.StringToColor.Convert("Red", typeof(Color), null, CultureInfo.InvariantCulture));
        var brush = Converters.StringToBrush.Convert("Blue", typeof(Brush), null, CultureInfo.InvariantCulture) as SolidColorBrush;
        Assert.IsNotNull(brush);
        Assert.AreEqual(Colors.Blue, brush.Color);
    }

    [TestMethod]
    public void GetLengthPresetConvertsLengthStrings()
    {
        Assert.AreEqual(42d, Converters.GetLength.ConvertFrom("42px"));
        Assert.AreEqual(96d, Converters.GetLength.ConvertFrom("1in"));
    }

    private enum PresetEnum
    {
        [System.ComponentModel.Description("Preset description")]
        [FieldDisplayName("Preset display name")]
        First,

        Second,
    }

    [AttributeUsage(AttributeTargets.Field)]
    private sealed class FieldDisplayNameAttribute : System.ComponentModel.DisplayNameAttribute
    {
        public FieldDisplayNameAttribute(string displayName)
            : base(displayName)
        {
        }
    }
}
