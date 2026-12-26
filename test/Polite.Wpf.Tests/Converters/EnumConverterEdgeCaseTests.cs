using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class EnumConverterEdgeCaseTests
{
    [TestMethod]
    public void DescriptionAndDisplayNameConvertersUseIsolatedCachesForSameEnum()
    {
        IValueConverter descriptionConverter = new EnumDescriptionConverter();
        IValueConverter displayNameConverter = new EnumDisplayNameConverter();

        Assert.AreEqual(
            "Both description",
            descriptionConverter.Convert(DualSample.Both, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Both display name",
            displayNameConverter.Convert(DualSample.Both, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Both description",
            descriptionConverter.Convert(DualSample.Both, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Both display name",
            displayNameConverter.Convert(DualSample.Both, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertSupportsEnumsWithEveryUnderlyingType()
    {
        IValueConverter converter = new EnumDescriptionConverter();

        Assert.AreEqual("A", converter.Convert(SByteEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("A", converter.Convert(ByteEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("A", converter.Convert(ShortEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("A", converter.Convert(UShortEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("A", converter.Convert(IntEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("A", converter.Convert(UIntEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("A", converter.Convert(LongEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("A", converter.Convert(ULongEnum.A, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("B", converter.Convert(ULongEnum.B, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertSupportsBclEnumsWithoutAttributes()
    {
        IValueConverter descriptionConverter = new EnumDescriptionConverter();
        IValueConverter displayNameConverter = new EnumDisplayNameConverter();

        Assert.AreEqual(
            "Monday",
            descriptionConverter.Convert(DayOfWeek.Monday, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Monday",
            displayNameConverter.Convert(DayOfWeek.Monday, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertReturnsDeclaredNameForDefinedFlagCombination()
    {
        IValueConverter converter = new EnumDescriptionConverter();

        Assert.AreEqual(
            "Read and write",
            converter.Convert(DefinedFlagSample.ReadWrite, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Read and write",
            converter.Convert(DefinedFlagSample.Read | DefinedFlagSample.Write, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "None",
            converter.Convert(DefinedFlagSample.None, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            DependencyProperty.UnsetValue,
            converter.Convert(DefinedFlagSample.Read | (DefinedFlagSample)8, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertReturnsAttributeTextVerbatimWithoutFormatting()
    {
        IValueConverter converter = new EnumDescriptionConverter();

        Assert.AreEqual(
            "{0} literal {1}",
            converter.Convert(PlaceholderSample.Value, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertReturnsStringInstance()
    {
        IValueConverter converter = new EnumDescriptionConverter();

        object result = converter.Convert(DualSample.Both, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.IsTrue(result is string);
        Assert.AreEqual("Both description", result);
    }

    [TestMethod]
    public void ConvertIgnoresParameterAndCultureAndTargetType()
    {
        IValueConverter descriptionConverter = new EnumDescriptionConverter();
        IValueConverter displayNameConverter = new EnumDisplayNameConverter();

        Assert.AreEqual(
            "Both description",
            descriptionConverter.Convert(DualSample.Both, typeof(object), 123, CultureInfo.GetCultureInfo("zh-CN")));
        Assert.AreEqual(
            "Both display name",
            displayNameConverter.Convert(DualSample.Both, typeof(object), "parameter", CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertThrowsInvalidOperationExceptionForDBNull()
    {
        IValueConverter converter = new EnumDescriptionConverter();

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => converter.Convert(DBNull.Value, typeof(string), null, CultureInfo.InvariantCulture));

        StringAssert.Contains(exception.Message, typeof(Enum).ToString());
    }

    [TestMethod]
    public void CustomAttributeConverterUsesSelectorAndFallsBackToFieldName()
    {
        IValueConverter converter = new CustomTagConverter();

        Assert.AreEqual(
            "tag:one",
            converter.Convert(CustomTagSample.Tagged, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Untagged",
            converter.Convert(CustomTagSample.Untagged, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void CustomAttributeConverterFallsBackToFieldNameWhenSelectorReturnsNull()
    {
        IValueConverter converter = new NullSelectorTagConverter();

        Assert.AreEqual(
            "Tagged",
            converter.Convert(NullSelectorSample.Tagged, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "Untagged",
            converter.Convert(NullSelectorSample.Untagged, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertIsThreadSafeAndCachesConsistently()
    {
        IValueConverter descriptionConverter = new EnumDescriptionConverter();
        IValueConverter displayNameConverter = new EnumDisplayNameConverter();
        var errors = new ConcurrentBag<Exception>();

        Parallel.For(0, 200, _ =>
        {
            try
            {
                Assert.AreEqual(
                    "Concurrent description",
                    descriptionConverter.Convert(ConcurrentSample.First, typeof(string), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(
                    "Concurrent display name",
                    displayNameConverter.Convert(ConcurrentSample.First, typeof(string), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(
                    "Second",
                    descriptionConverter.Convert(ConcurrentSample.Second, typeof(string), null, CultureInfo.InvariantCulture));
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

    private enum DualSample
    {
        [Description("Both description")]
        [FieldDisplayName("Both display name")]
        Both,
    }

    private enum SByteEnum : sbyte
    {
        A = 1,
    }

    private enum ByteEnum : byte
    {
        A = 1,
    }

    private enum ShortEnum : short
    {
        A = 1,
    }

    private enum UShortEnum : ushort
    {
        A = 1,
    }

    private enum IntEnum
    {
        A = 1,
    }

    private enum UIntEnum : uint
    {
        A = 1,
    }

    private enum LongEnum : long
    {
        A = 1,
    }

    private enum ULongEnum : ulong
    {
        A = 1,
        B = ulong.MaxValue,
    }

    [Flags]
    private enum DefinedFlagSample
    {
        None = 0,
        Read = 1,
        Write = 2,

        [Description("Read and write")]
        ReadWrite = Read | Write,
    }

    private enum PlaceholderSample
    {
        [Description("{0} literal {1}")]
        Value,
    }

    private enum ConcurrentSample
    {
        [Description("Concurrent description")]
        [FieldDisplayName("Concurrent display name")]
        First,

        Second,
    }

    [AttributeUsage(AttributeTargets.Field)]
    private sealed class FieldDisplayNameAttribute : DisplayNameAttribute
    {
        public FieldDisplayNameAttribute(string displayName)
            : base(displayName)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    private sealed class CustomTagAttribute : Attribute
    {
        public CustomTagAttribute(string tag)
        {
            Tag = tag;
        }

        public string Tag { get; }
    }

    private sealed class CustomTagConverter : EnumConverter<CustomTagAttribute>
    {
        protected override Func<CustomTagAttribute?, string?> DisplaySelector =>
            attribute => attribute is null ? null : "tag:" + attribute.Tag;
    }

    private sealed class NullSelectorTagConverter : EnumConverter<CustomTagAttribute>
    {
        protected override Func<CustomTagAttribute?, string?> DisplaySelector => _ => null;
    }

    private enum CustomTagSample
    {
        [CustomTag("one")]
        Tagged,
        Untagged,
    }

    private enum NullSelectorSample
    {
        [CustomTag("one")]
        Tagged,
        Untagged,
    }
}
