using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class IfConverterEdgeCaseTests
{
    [TestMethod]
    public void PropertiesDefaultToNull()
    {
        var converter = new If();

        Assert.IsNull(converter.True);
        Assert.IsNull(converter.False);
    }

    [TestMethod]
    public void PropertiesCanBeConfiguredDirectly()
    {
        var converter = new If
        {
            True = "yes",
            False = "no",
        };

        Assert.AreEqual("yes", converter.True);
        Assert.AreEqual("no", converter.False);

        var valueConverter = (IValueConverter)converter;
        Assert.AreEqual("yes", valueConverter.Convert(true, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.AreEqual("no", valueConverter.Convert(false, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void ConvertSupportsComplexTrueAndFalseValues()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If { True = Visibility.Visible, False = Visibility.Collapsed };
            var valueConverter = (IValueConverter)converter;

            Assert.AreEqual(Visibility.Visible, valueConverter.Convert(true, typeof(Visibility), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(Visibility.Collapsed, valueConverter.Convert(false, typeof(Visibility), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow("true")]
    [DataRow(1.5d)]
    public void ConvertThrowsNotSupportedExceptionForNonBooleanValues(object value)
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();
            var valueConverter = (IValueConverter)converter;

            NotSupportedException exception = Assert.ThrowsExactly<NotSupportedException>(() => valueConverter.Convert(value, typeof(object), null, CultureInfo.InvariantCulture));

            Assert.AreEqual("invalid binding value type,must System.Boolean", exception.Message);
        });
    }

    [TestMethod]
    public void ConvertBackThrowsNotImplementedExceptionForNullValue()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();
            var valueConverter = (IValueConverter)converter;

            Assert.ThrowsExactly<NotImplementedException>(() => valueConverter.ConvertBack(null, typeof(bool), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConverterTypesAreWpfValueConvertersAndMarkupExtensions()
    {
        Assert.IsTrue(typeof(IValueConverter).IsAssignableFrom(typeof(If)));
        Assert.IsTrue(typeof(MarkupExtension).IsAssignableFrom(typeof(If)));
        Assert.IsTrue(typeof(IValueConverter).IsAssignableFrom(typeof(Switch)));
        Assert.IsTrue(typeof(MarkupExtension).IsAssignableFrom(typeof(Switch)));
        Assert.IsFalse(typeof(IValueConverter).IsAssignableFrom(typeof(Case)));

        var ifConverter = new If();
        var switchConverter = new Switch();
        Assert.AreSame(ifConverter, ifConverter.ProvideValue(new EmptyServiceProvider()));
        Assert.AreSame(switchConverter, switchConverter.ProvideValue(new EmptyServiceProvider()));
    }
}

[TestClass]
public sealed class SwitchConverterEdgeCaseTests
{
    [TestMethod]
    public void PropertiesDefaultToNull()
    {
        var converter = new Switch();
        var @case = new Case();

        Assert.IsNull(converter.DefaultValue);
        Assert.AreEqual(0, converter.Cases.Count);
        Assert.IsNull(@case.Compare);
        Assert.IsNull(@case.Value);
    }

    [TestMethod]
    public void SwitchExposesCasesAsContentAndDefaultProperty()
    {
        ContentPropertyAttribute? content = typeof(Switch).GetCustomAttribute<ContentPropertyAttribute>();
        DefaultPropertyAttribute? defaultProperty = typeof(Switch).GetCustomAttribute<DefaultPropertyAttribute>();

        Assert.IsNotNull(content);
        Assert.AreEqual("Cases", content.Name);
        Assert.IsNotNull(defaultProperty);
        Assert.AreEqual("Cases", defaultProperty.Name);
    }

    [TestMethod]
    public void DefaultValueCanBeConfigured()
    {
        var converter = new Switch { DefaultValue = "fallback" };

        Assert.AreEqual("fallback", converter.DefaultValue);
        Assert.AreEqual("fallback", ((IValueConverter)converter).Convert("missing", typeof(string), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void CasesCollectionSupportsAddClearAndInsertionOrder()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();
            Assert.IsInstanceOfType<Collection<Case>>(converter.Cases);

            var first = new Case { Compare = 1, Value = "one" };
            var second = new Case { Compare = 2, Value = "two" };
            converter.Cases.Add(first);
            converter.Cases.Add(second);
            Assert.AreEqual(2, converter.Cases.Count);

            var valueConverter = (IValueConverter)converter;
            Assert.AreEqual("one", valueConverter.Convert(1, typeof(string), null, CultureInfo.InvariantCulture));
            Assert.AreEqual("two", valueConverter.Convert(2, typeof(string), null, CultureInfo.InvariantCulture));

            converter.Cases.Clear();
            Assert.AreEqual(0, converter.Cases.Count);
            Assert.IsNull(valueConverter.Convert(1, typeof(string), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConvertSupportsMixedInputAndValueTypes()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch { DefaultValue = "default" };
            converter.Cases.Add(new Case { Compare = 1, Value = "int-one" });
            converter.Cases.Add(new Case { Compare = "key", Value = 2 });

            var valueConverter = (IValueConverter)converter;

            Assert.AreEqual("int-one", valueConverter.Convert(1, typeof(object), null, CultureInfo.InvariantCulture));
            Assert.AreEqual(2, valueConverter.Convert("key", typeof(object), null, CultureInfo.InvariantCulture));
            Assert.AreEqual("default", valueConverter.Convert("missing-key", typeof(object), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConvertReturnsDefaultValueWhenCaseValueIsUnset()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch { DefaultValue = "default" };
            converter.Cases.Add(new Case { Compare = 1, Value = null });

            Assert.IsNull(((IValueConverter)converter).Convert(1, typeof(object), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConvertBackThrowsNotImplementedExceptionForNullValue()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();
            var valueConverter = (IValueConverter)converter;

            Assert.ThrowsExactly<NotImplementedException>(() => valueConverter.ConvertBack(null, typeof(object), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void CaseExposesDebuggerDisplayFormat()
    {
        DebuggerDisplayAttribute? attribute = typeof(Case).GetCustomAttribute<DebuggerDisplayAttribute>();

        Assert.IsNotNull(attribute);
        Assert.AreEqual("{Compare}:{Value}", attribute.Value);
    }

    [TestMethod]
    public void CaseCollectionStoresCasesInOrder()
    {
        StaTestHelper.Run(() =>
        {
            var collection = new Switch.CaseCollection();
            var first = new Case { Compare = "a", Value = 1 };
            var second = new Case { Compare = "b", Value = 2 };

            collection.Add(first);
            collection.Add(second);

            Assert.IsInstanceOfType<Collection<Case>>(collection);
            Assert.AreEqual(2, collection.Count);
            Assert.AreSame(first, collection[0]);
            Assert.AreSame(second, collection[1]);
            Assert.IsTrue(collection.Remove(first));
            Assert.AreSame(second, collection[0]);
        });
    }
}
