using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class CompositeConverterEdgeCaseTests
{
    [TestMethod]
    public void NestedCompositeConvertersAreAppliedInOrder()
    {
        var inner = new CompositeConverter();
        inner.Converters.Add(new FuncConverter((value, targetType, parameter, culture) => value + "-inner1"));
        inner.Converters.Add(new FuncConverter((value, targetType, parameter, culture) => value + "-inner2"));

        var outer = new CompositeConverter();
        outer.Converters.Add(new FuncConverter((value, targetType, parameter, culture) => value + "-outer1"));
        outer.Converters.Add(inner);
        outer.Converters.Add(new FuncConverter((value, targetType, parameter, culture) => value + "-outer2"));

        Assert.AreEqual(
            "start-outer1-inner1-inner2-outer2",
            ((IValueConverter)outer).Convert("start", typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void UnsetValueIsPassedToFollowingConverters()
    {
        var seen = new List<object?>();
        var converter = new CompositeConverter();
        converter.Converters.Add(new FuncConverter((value, targetType, parameter, culture) => DependencyProperty.UnsetValue));
        converter.Converters.Add(new FuncConverter((value, targetType, parameter, culture) =>
        {
            seen.Add(value);
            return "done";
        }));

        object? result = ((IValueConverter)converter).Convert("start", typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual("done", result);
        Assert.AreEqual(1, seen.Count);
        Assert.AreEqual(DependencyProperty.UnsetValue, seen[0]);
    }

    [TestMethod]
    public void ConvertersReceiveNullInput()
    {
        var converter = new CompositeConverter();
        converter.Converters.Add(new FuncConverter((value, targetType, parameter, culture) => value ?? "was-null"));

        Assert.AreEqual(
            "was-null",
            ((IValueConverter)converter).Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void InputConvertAcceptsAnyValueTypeWithoutValidation()
    {
        var converter = new CompositeConverter();

        object? result = ((IValueConverter)converter).Convert(42, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(42, result);
    }

    [TestMethod]
    public void ConvertersCollectionSupportsRemoveInsertAndClear()
    {
        var converter = new CompositeConverter();
        IValueConverter first = new FuncConverter((value, targetType, parameter, culture) => value + "1");
        IValueConverter second = new FuncConverter((value, targetType, parameter, culture) => value + "2");
        converter.Converters.Add(first);
        converter.Converters.Add(second);

        Assert.AreEqual("x12", ((IValueConverter)converter).Convert("x", typeof(string), null, CultureInfo.InvariantCulture));

        converter.Converters.Remove(first);
        Assert.AreEqual("x2", ((IValueConverter)converter).Convert("x", typeof(string), null, CultureInfo.InvariantCulture));

        converter.Converters.Insert(0, first);
        Assert.AreEqual("x12", ((IValueConverter)converter).Convert("x", typeof(string), null, CultureInfo.InvariantCulture));

        converter.Converters.Clear();
        Assert.AreEqual("x", ((IValueConverter)converter).Convert("x", typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConverterCollectionIsACollectionOfIValueConverter()
    {
        var converter = new CompositeConverter();

        Assert.IsInstanceOfType<CompositeConverter.ConverterCollection>(converter.Converters);
        Assert.IsInstanceOfType<System.Collections.ObjectModel.Collection<IValueConverter>>(converter.Converters);
    }

    [TestMethod]
    public void CompositeConverterExposesConvertersAsContentAndDefaultProperty()
    {
        ContentPropertyAttribute? content = typeof(CompositeConverter).GetCustomAttribute<ContentPropertyAttribute>();
        DefaultPropertyAttribute? defaultProperty = typeof(CompositeConverter).GetCustomAttribute<DefaultPropertyAttribute>();

        Assert.IsNotNull(content);
        Assert.AreEqual("Converters", content.Name);
        Assert.IsNotNull(defaultProperty);
        Assert.AreEqual("Converters", defaultProperty.Name);
    }
}

[TestClass]
public sealed class TopLevelConverterEdgeCaseTests
{
    [TestMethod]
    public void DebugConverterReturnsValueUnchangedWithDefaultMessage()
    {
        var converter = new DebugConverter();
        var value = new object();

        object? result = ((IValueConverter)converter).Convert(value, typeof(object), null, CultureInfo.InvariantCulture);

        Assert.AreSame(value, result);
    }

    [TestMethod]
    public void DebugConverterConvertBackThrowsNotImplementedExceptionWithArguments()
    {
        var converter = new DebugConverter();

        Assert.ThrowsExactly<NotImplementedException>(
            () => ((IValueConverter)converter).ConvertBack(
                "value",
                typeof(string),
                "parameter",
                CultureInfo.GetCultureInfo("de-DE")));
    }

    [TestMethod]
    public void FuncConverterCreatedFromImplicitOperatorThrowsOnConvertBack()
    {
        FuncConverter first = (Func<object, Type, object, CultureInfo, object>)((v, t, p, c) => v);
        FuncConverter second = (Func<object, Type, object, object>)((v, t, p) => v);

        Assert.ThrowsExactly<NotImplementedException>(
            () => ((IValueConverter)first).ConvertBack("value", typeof(object), null, CultureInfo.InvariantCulture));
        Assert.ThrowsExactly<NotImplementedException>(
            () => ((IValueConverter)second).ConvertBack("value", typeof(object), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void FuncConverterCreateReturnsConverterThatThrowsOnConvertBack()
    {
        IValueConverter converter = FuncConverter.Create((v, t, p, c) => v);

        Assert.ThrowsExactly<NotImplementedException>(
            () => converter.ConvertBack("value", typeof(object), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void FuncConverterPropagatesDelegateResultIncludingNull()
    {
        var converter = new FuncConverter((v, t, p, c) => null!);

        object? result = ((IValueConverter)converter).Convert("value", typeof(string), null, CultureInfo.InvariantCulture);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void FuncConverterPropagatesDelegateException()
    {
        var converter = new FuncConverter((v, t, p, c) => throw new InvalidOperationException("delegate failure"));

        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => ((IValueConverter)converter).Convert("value", typeof(string), null, CultureInfo.InvariantCulture));

        Assert.AreEqual("delegate failure", exception.Message);
    }

    [TestMethod]
    public void FuncConverterConstructedWithNullCultureDelegateReturnsUnsetValue()
    {
        var converter = new FuncConverter((Func<object, Type, object, CultureInfo, object>)null!);

        object? result = ((IValueConverter)converter).Convert("value", typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(DependencyProperty.UnsetValue, result);
    }

    [TestMethod]
    public void FuncConverterConstructedWithNullSimpleDelegateReturnsUnsetValue()
    {
        var converter = new FuncConverter((Func<object, Type, object, object>)null!);

        object? result = ((IValueConverter)converter).Convert("value", typeof(string), null, CultureInfo.InvariantCulture);

        Assert.AreEqual(DependencyProperty.UnsetValue, result);
    }

    [TestMethod]
    public void PrintConverterConvertBackIgnoresPrintableFlagAndReturnsValue()
    {
        var converter = new PrintConverter { Printable = false };
        var value = new object();

        object? result = ((IValueConverter)converter).ConvertBack(
            value,
            typeof(object),
            new object(),
            CultureInfo.GetCultureInfo("fr-FR"));

        Assert.AreSame(value, result);
    }

    [TestMethod]
    public void PrintConverterPrintableCanBeToggledBackToFalse()
    {
        var converter = new PrintConverter { Printable = true };

        Assert.IsTrue(converter.Printable);
        converter.Printable = false;
        Assert.IsFalse(converter.Printable);

        var value = new object();
        Assert.AreSame(
            value,
            ((IValueConverter)converter).Convert(value, typeof(object), null, CultureInfo.InvariantCulture));
    }
}
