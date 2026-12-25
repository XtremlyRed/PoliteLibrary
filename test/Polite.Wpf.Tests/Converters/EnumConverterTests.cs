using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class EnumConverterTests
{
    [TestMethod]
    public void EnumDescriptionConverterUsesDescriptionAttribute()
    {
        EnumDescriptionConverter converter = new();

        object? result = ((IValueConverter)converter).Convert(DescriptionSample.First, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("First description", result);
    }

    [TestMethod]
    public void EnumDescriptionConverterFallsBackToFieldName()
    {
        EnumDescriptionConverter converter = new();

        object? result = ((IValueConverter)converter).Convert(DescriptionSample.Second, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("Second", result);
    }

    [TestMethod]
    public void EnumDescriptionConverterPreservesEmptyDescription()
    {
        EnumDescriptionConverter converter = new();

        object? result = ((IValueConverter)converter).Convert(DescriptionSample.EmptyDescription, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(string.Empty, result);
    }

    [TestMethod]
    public void EnumDisplayNameConverterUsesDisplayNameAttribute()
    {
        EnumDisplayNameConverter converter = new();

        object? result = ((IValueConverter)converter).Convert(DisplayNameSample.First, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("First display name", result);
    }

    [TestMethod]
    public void EnumDisplayNameConverterFallsBackToFieldName()
    {
        EnumDisplayNameConverter converter = new();

        object? result = ((IValueConverter)converter).Convert(DisplayNameSample.Second, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("Second", result);
    }

    [TestMethod]
    public void EnumDisplayNameConverterPreservesEmptyDisplayName()
    {
        EnumDisplayNameConverter converter = new();

        object? result = ((IValueConverter)converter).Convert(DisplayNameSample.EmptyDisplayName, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(string.Empty, result);
    }

    [TestMethod]
    public void ConvertThrowsInvalidOperationExceptionForNullValue()
    {
        foreach (EnumConverter<DescriptionAttribute> converter in new EnumConverter<DescriptionAttribute>[] { new EnumDescriptionConverter() })
        {
            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => ((IValueConverter)converter).Convert(null!, typeof(string), null, CultureInfo.InvariantCulture));

            StringAssert.Contains(exception.Message, "invalid data type, must be : System.Enum");
        }
    }

    [TestMethod]
    public void ConvertThrowsInvalidOperationExceptionForNonEnumValue()
    {
        foreach (IValueConverter converter in new IValueConverter[] { new EnumDescriptionConverter(), new EnumDisplayNameConverter() })
        {
            InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => converter.Convert(42, typeof(string), null, CultureInfo.InvariantCulture));

            StringAssert.Contains(exception.Message, "invalid data type, must be : System.Enum");
        }
    }

    [TestMethod]
    public void ConvertReturnsUnsetValueForUndefinedEnumValue()
    {
        EnumDescriptionConverter converter = new();

        object? result = ((IValueConverter)converter).Convert((DescriptionSample)999, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreSame(DependencyProperty.UnsetValue, result);
    }

    [TestMethod]
    public void ConvertReturnsUnsetValueForFlagCombination()
    {
        EnumDescriptionConverter converter = new();

        object? result = ((IValueConverter)converter).Convert(FlagSample.First | FlagSample.Second, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreSame(DependencyProperty.UnsetValue, result);
    }

    [TestMethod]
    public void ConvertUsesCacheForRepeatedConversions()
    {
        EnumDescriptionConverter converter = new();
        IValueConverter valueConverter = converter;

        object? first = valueConverter.Convert(DescriptionSample.First, typeof(string), null, CultureInfo.InvariantCulture);
        object? second = valueConverter.Convert(DescriptionSample.First, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("First description", first);
        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        EnumDescriptionConverter converter = new();
        CultureInfo culture = CultureInfo.GetCultureInfo("tr-TR");

        object? result = ((IValueConverter)converter).Convert(DescriptionSample.First, typeof(int), new object(), culture);

        Assert.AreEqual("First description", result);
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        EnumDescriptionConverter converter = new();

        Assert.ThrowsExactly<NotSupportedException>(() => ((IValueConverter)converter).ConvertBack("First description", typeof(DescriptionSample), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        EnumDescriptionConverter converter = new();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    private enum DescriptionSample
    {
        [System.ComponentModel.Description("First description")]
        First,

        Second,

        [System.ComponentModel.Description("")]
        EmptyDescription,
    }

    private enum DisplayNameSample
    {
        [FieldDisplayName("First display name")]
        First,

        Second,

        [FieldDisplayName("")]
        EmptyDisplayName,
    }

    [AttributeUsage(AttributeTargets.Field)]
    private sealed class FieldDisplayNameAttribute : System.ComponentModel.DisplayNameAttribute
    {
        public FieldDisplayNameAttribute(string displayName)
            : base(displayName)
        {
        }
    }

    [Flags]
    private enum FlagSample
    {
        None = 0,
        First = 1,
        Second = 2,
    }
}
