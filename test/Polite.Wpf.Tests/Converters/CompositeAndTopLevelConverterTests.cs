using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class CompositeConverterTests
{
    [TestMethod]
    public void ConvertersCollectionIsEmptyByDefault()
    {
        var converter = new CompositeConverter();

        Assert.IsNotNull(converter.Converters);
        Assert.AreEqual(0, converter.Converters.Count);
    }

    [TestMethod]
    public void ConvertReturnsInputWhenNoConvertersAreConfigured()
    {
        var converter = new CompositeConverter();
        var value = new object();

        object? result = ((IValueConverter)converter).Convert(value, typeof(object), null, CultureInfo.InvariantCulture);

        Assert.AreSame(value, result);
    }

    [TestMethod]
    public void ConvertReturnsNullWhenNoConvertersAreConfiguredAndInputIsNull()
    {
        var converter = new CompositeConverter();

        object? result = ((IValueConverter)converter).Convert(null, typeof(object), null, CultureInfo.InvariantCulture);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ConvertAppliesConvertersInOrder()
    {
        var converter = new CompositeConverter();
        converter.Converters.Add(new AppendConverter("a"));
        converter.Converters.Add(new AppendConverter("b"));

        object? result = ((IValueConverter)converter).Convert("input", typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("inputab", result);
    }

    [TestMethod]
    public void ConvertForwardsTargetTypeParameterAndCultureToEachConverter()
    {
        var first = new RecordingConverter("first");
        var second = new RecordingConverter("second");
        var converter = new CompositeConverter();
        converter.Converters.Add(first);
        converter.Converters.Add(second);
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var parameter = new object();

        object? result = ((IValueConverter)converter).Convert(
            "value",
            typeof(DateTime),
            parameter,
            culture);

        Assert.AreEqual("second", result);
        Assert.AreEqual("value", first.ReceivedValue);
        Assert.AreSame(typeof(DateTime), first.ReceivedTargetType);
        Assert.AreSame(parameter, first.ReceivedParameter);
        Assert.AreSame(culture, first.ReceivedCulture);
        Assert.AreEqual("first", second.ReceivedValue);
        Assert.AreSame(typeof(DateTime), second.ReceivedTargetType);
        Assert.AreSame(parameter, second.ReceivedParameter);
        Assert.AreSame(culture, second.ReceivedCulture);
    }

    [TestMethod]
    public void ConvertPassesPreviousResultToNextConverterAndAllowsNull()
    {
        var nullRecorder = new NullRecordingConverter();
        var converter = new CompositeConverter();
        converter.Converters.Add(new AppendConverter("a"));
        converter.Converters.Add(nullRecorder);

        object? result = ((IValueConverter)converter).Convert("input", typeof(string), null, CultureInfo.InvariantCulture);

        Assert.IsNull(result);
        Assert.IsTrue(nullRecorder.WasCalled);
        Assert.AreEqual("inputa", nullRecorder.ReceivedValue);
    }

    [TestMethod]
    public void ConvertersCollectionSupportsAddingAndRemovingItems()
    {
        var converter = new CompositeConverter();
        var item = new AppendConverter("a");

        converter.Converters.Add(item);
        Assert.AreEqual(1, converter.Converters.Count);

        converter.Converters.Remove(item);
        Assert.AreEqual(0, converter.Converters.Count);
    }

    [TestMethod]
    public void ConvertBackThrowsNotSupportedException()
    {
        var converter = new CompositeConverter();

        Assert.ThrowsExactly<NotSupportedException>(
            () => ((IValueConverter)converter).ConvertBack("value", typeof(object), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ProvideValueReturnsTheConverterInstance()
    {
        var converter = new CompositeConverter();

        Assert.AreSame(converter, converter.ProvideValue(new EmptyServiceProvider()));
    }

    private sealed class AppendConverter : IValueConverter
    {
        private readonly string suffix;

        public AppendConverter(string suffix)
        {
            this.suffix = suffix;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value + suffix;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class RecordingConverter : IValueConverter
    {
        private readonly object result;

        public RecordingConverter(object result)
        {
            this.result = result;
        }

        public object? ReceivedValue { get; private set; }
        public Type? ReceivedTargetType { get; private set; }
        public object? ReceivedParameter { get; private set; }
        public CultureInfo? ReceivedCulture { get; private set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            ReceivedValue = value;
            ReceivedTargetType = targetType;
            ReceivedParameter = parameter;
            ReceivedCulture = culture;
            return result;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class NullRecordingConverter : IValueConverter
    {
        public object? ReceivedValue { get; private set; }
        public bool WasCalled { get; private set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            WasCalled = true;
            ReceivedValue = value;
            return null!;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}

[TestClass]
public sealed class DebugConverterTests
{
    [TestMethod]
    public void MessageAndFormatDefaultToNullAndCanBeSet()
    {
        var converter = new DebugConverter();

        Assert.IsNull(converter.Message);
        Assert.IsNull(converter.Format);

        converter.Message = "debug: {0}";
        converter.Format = "G";

        Assert.AreEqual("debug: {0}", converter.Message);
        Assert.AreEqual("G", converter.Format);
    }

    [TestMethod]
    public void ConvertReturnsOriginalValue()
    {
        var converter = new DebugConverter
        {
            Message = "debug: {0}",
            Format = "G",
        };
        var value = new object();

        object? result = ((IValueConverter)converter).Convert(value, typeof(object), null!, CultureInfo.InvariantCulture);

        Assert.AreSame(value, result);
    }

    [TestMethod]
    public void ConvertReturnsOriginalFormattableValue()
    {
        var converter = new DebugConverter
        {
            Message = "debug: {0}",
            Format = "G",
        };

        object? result = ((IValueConverter)converter).Convert(123, typeof(int), null!, CultureInfo.InvariantCulture);

        Assert.AreEqual(123, result);
    }

    [TestMethod]
    public void ConvertReturnsNullWhenValueIsNull()
    {
        var converter = new DebugConverter
        {
            Message = "debug: {0}",
            Format = "G",
        };

        object? result = ((IValueConverter)converter).Convert(null!, typeof(object), null!, CultureInfo.InvariantCulture);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ConvertBackThrowsNotImplementedException()
    {
        var converter = new DebugConverter();

        Assert.ThrowsExactly<NotImplementedException>(
            () => ((IValueConverter)converter).ConvertBack("value", typeof(object), null!, CultureInfo.InvariantCulture));
    }
}

[TestClass]
public sealed class FuncConverterTests
{
    [TestMethod]
    public void ConstructorWithCultureDelegateForwardsAllArguments()
    {
        object? receivedValue = null;
        Type? receivedTargetType = null;
        object? receivedParameter = null;
        CultureInfo? receivedCulture = null;
        var culture = CultureInfo.GetCultureInfo("de-DE");
        var parameter = new object();
        var value = new object();

        var converter = new FuncConverter((v, t, p, c) =>
        {
            receivedValue = v;
            receivedTargetType = t;
            receivedParameter = p;
            receivedCulture = c;
            return "converted";
        });

        object? result = ((IValueConverter)converter).Convert(value, typeof(string), parameter, culture);

        Assert.AreEqual("converted", result);
        Assert.AreSame(value, receivedValue);
        Assert.AreSame(typeof(string), receivedTargetType);
        Assert.AreSame(parameter, receivedParameter);
        Assert.AreSame(culture, receivedCulture);
    }

    [TestMethod]
    public void ConstructorWithoutCultureDelegateForwardsAllArguments()
    {
        object? receivedValue = null;
        Type? receivedTargetType = null;
        object? receivedParameter = null;
        var parameter = new object();
        var value = new object();

        var converter = new FuncConverter((v, t, p) =>
        {
            receivedValue = v;
            receivedTargetType = t;
            receivedParameter = p;
            return "converted";
        });

        object? result = ((IValueConverter)converter).Convert(
            value,
            typeof(string),
            parameter,
            CultureInfo.InvariantCulture);

        Assert.AreEqual("converted", result);
        Assert.AreSame(value, receivedValue);
        Assert.AreSame(typeof(string), receivedTargetType);
        Assert.AreSame(parameter, receivedParameter);
    }

    [TestMethod]
    public void ConvertPassesNullValueAndParameterToDelegate()
    {
        object? receivedValue = new object();
        object? receivedParameter = new object();
        var converter = new FuncConverter((v, t, p, c) =>
        {
            receivedValue = v;
            receivedParameter = p;
            return "converted";
        });

        object? result = ((IValueConverter)converter).Convert(
            null,
            typeof(string),
            null,
            CultureInfo.InvariantCulture);

        Assert.AreEqual("converted", result);
        Assert.IsNull(receivedValue);
        Assert.IsNull(receivedParameter);
    }

    [TestMethod]
    public void ImplicitOperatorFromCultureDelegateCreatesConverter()
    {
        FuncConverter converter = (Func<object, Type, object, CultureInfo, object>)((v, t, p, c) => "converted");

        object? result = ((IValueConverter)converter).Convert("value", typeof(string), new object(), CultureInfo.InvariantCulture);

        Assert.AreEqual("converted", result);
    }

    [TestMethod]
    public void ImplicitOperatorFromSimpleDelegateCreatesConverter()
    {
        FuncConverter converter = (Func<object, Type, object, object>)((v, t, p) => "converted");

        object? result = ((IValueConverter)converter).Convert("value", typeof(string), new object(), CultureInfo.InvariantCulture);

        Assert.AreEqual("converted", result);
    }

    [TestMethod]
    public void ImplicitOperatorThrowsArgumentNullExceptionForNullDelegate()
    {
        Func<object, Type, object, CultureInfo, object>? first = null;
        Func<object, Type, object, object>? second = null;

        Assert.ThrowsExactly<ArgumentNullException>(() => { FuncConverter _ = first!; });
        Assert.ThrowsExactly<ArgumentNullException>(() => { FuncConverter _ = second!; });
    }

    [TestMethod]
    public void CreateWithCultureDelegateReturnsWorkingConverter()
    {
        IValueConverter converter = FuncConverter.Create((v, t, p, c) => "converted");

        Assert.AreEqual(
            "converted",
            converter.Convert("value", typeof(string), new object(), CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void CreateWithSimpleDelegateReturnsWorkingConverter()
    {
        IValueConverter converter = FuncConverter.Create((v, t, p) => "converted");

        Assert.AreEqual(
            "converted",
            converter.Convert("value", typeof(string), new object(), CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void CreateThrowsArgumentNullExceptionForNullDelegate()
    {
        Assert.ThrowsExactly<ArgumentNullException>(
            () => FuncConverter.Create((Func<object, Type, object, CultureInfo, object>)null!));
        Assert.ThrowsExactly<ArgumentNullException>(
            () => FuncConverter.Create((Func<object, Type, object, object>)null!));
    }

    [TestMethod]
    public void ConvertBackThrowsNotImplementedException()
    {
        var converter = new FuncConverter((v, t, p, c) => v);

        Assert.ThrowsExactly<NotImplementedException>(
            () => ((IValueConverter)converter).ConvertBack("value", typeof(object), new object(), CultureInfo.InvariantCulture));
    }
}

[TestClass]
public sealed class PrintConverterTests
{
    [TestMethod]
    public void PrintableDefaultsToFalse()
    {
        var converter = new PrintConverter();

        Assert.IsFalse(converter.Printable);
    }

    [TestMethod]
    public void ConvertReturnsOriginalValueWhenNotPrintable()
    {
        var converter = new PrintConverter();
        var value = new object();

        object? result = ((IValueConverter)converter).Convert(value, typeof(object), null, CultureInfo.InvariantCulture);

        Assert.AreSame(value, result);
    }

    [TestMethod]
    public void ConvertReturnsNullWhenValueIsNull()
    {
        var converter = new PrintConverter();

        object? result = ((IValueConverter)converter).Convert(null, typeof(object), null, CultureInfo.InvariantCulture);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ConvertBackReturnsOriginalValue()
    {
        var converter = new PrintConverter();
        var value = new object();

        object? result = ((IValueConverter)converter).ConvertBack(value, typeof(object), null, CultureInfo.InvariantCulture);

        Assert.AreSame(value, result);
    }

    [TestMethod]
    public void PrintableBehaviorInvokesConfiguredFunctionOnlyWhenPrintable()
    {
        object? received = null;
        bool invoked = false;
        PrintConverter.SetObjectToStringConverter(value =>
        {
            invoked = true;
            received = value;
            return "display text";
        });

        try
        {
            var value = new object();
            var printableConverter = new PrintConverter { Printable = true };

            object? printableResult = ((IValueConverter)printableConverter).Convert(
                value,
                typeof(object),
                null,
                CultureInfo.InvariantCulture);

            Assert.AreSame(value, printableResult);
            Assert.IsTrue(invoked);
            Assert.AreSame(value, received);

            invoked = false;
            received = null;
            var nonPrintableConverter = new PrintConverter { Printable = false };

            object? nonPrintableResult = ((IValueConverter)nonPrintableConverter).Convert(
                "value",
                typeof(string),
                null,
                CultureInfo.InvariantCulture);

            Assert.AreEqual("value", nonPrintableResult);
            Assert.IsFalse(invoked);
            Assert.IsNull(received);

            PrintConverter.SetObjectToStringConverter(null!);
            object? resultWithoutFunction = ((IValueConverter)printableConverter).Convert(
                value,
                typeof(object),
                null,
                CultureInfo.InvariantCulture);

            Assert.AreSame(value, resultWithoutFunction);
        }
        finally
        {
            PrintConverter.SetObjectToStringConverter(null!);
        }
    }
}
