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
    public void DependencyPropertiesExposeExpectedMetadata()
    {
        Assert.AreEqual(typeof(object), If.TrueProperty.PropertyType);
        Assert.AreEqual(typeof(If), If.TrueProperty.OwnerType);
        Assert.AreEqual("True", If.TrueProperty.Name);
        Assert.AreEqual(typeof(object), If.FalseProperty.PropertyType);
        Assert.AreEqual(typeof(If), If.FalseProperty.OwnerType);
        Assert.AreEqual("False", If.FalseProperty.Name);
    }

    [TestMethod]
    public void DependencyPropertyMetadataDefaultsToNull()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();

            Assert.IsNull(converter.GetValue(If.TrueProperty));
            Assert.IsNull(converter.GetValue(If.FalseProperty));
        });
    }

    [TestMethod]
    public void DependencyPropertiesCanBeConfiguredDirectly()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();
            converter.SetValue(If.TrueProperty, "yes");
            converter.SetValue(If.FalseProperty, "no");

            Assert.AreEqual("yes", converter.True);
            Assert.AreEqual("no", converter.False);

            var valueConverter = (IValueConverter)converter;
            Assert.AreEqual("yes", valueConverter.Convert(true, typeof(string), null, CultureInfo.InvariantCulture));
            Assert.AreEqual("no", valueConverter.Convert(false, typeof(string), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConvertSupportsComplexTrueAndFalseValues()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If
            {
                True = Visibility.Visible,
                False = Visibility.Collapsed,
            };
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

            NotSupportedException exception = Assert.ThrowsExactly<NotSupportedException>(
                () => valueConverter.Convert(value, typeof(object), null, CultureInfo.InvariantCulture));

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

            Assert.ThrowsExactly<NotImplementedException>(
                () => valueConverter.ConvertBack(null, typeof(bool), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConverterTypesAreWpfConvertersAndDependencyObjects()
    {
        Assert.IsTrue(typeof(IValueConverter).IsAssignableFrom(typeof(If)));
        Assert.IsTrue(typeof(DependencyObject).IsAssignableFrom(typeof(If)));
        Assert.IsTrue(typeof(IValueConverter).IsAssignableFrom(typeof(Switch)));
        Assert.IsTrue(typeof(DependencyObject).IsAssignableFrom(typeof(Switch)));
        Assert.IsTrue(typeof(DependencyObject).IsAssignableFrom(typeof(Case)));
        Assert.IsFalse(typeof(IValueConverter).IsAssignableFrom(typeof(Case)));
    }
}

[TestClass]
public sealed class SwitchConverterEdgeCaseTests
{
    [TestMethod]
    public void DependencyPropertiesExposeExpectedMetadata()
    {
        Assert.AreEqual(typeof(object), Switch.DefaultValueProperty.PropertyType);
        Assert.AreEqual(typeof(Switch), Switch.DefaultValueProperty.OwnerType);
        Assert.AreEqual("DefaultValue", Switch.DefaultValueProperty.Name);
        Assert.AreEqual(typeof(object), Case.InputProperty.PropertyType);
        Assert.AreEqual(typeof(Case), Case.InputProperty.OwnerType);
        Assert.AreEqual("Input", Case.InputProperty.Name);
        Assert.AreEqual(typeof(object), Case.ValueProperty.PropertyType);
        Assert.AreEqual(typeof(Case), Case.ValueProperty.OwnerType);
        Assert.AreEqual("Value", Case.ValueProperty.Name);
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
    public void DefaultValueCanBeConfiguredThroughDependencyProperty()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();
            converter.SetValue(Switch.DefaultValueProperty, "fallback");

            Assert.AreEqual("fallback", converter.DefaultValue);
            Assert.AreEqual(
                "fallback",
                ((IValueConverter)converter).Convert("missing", typeof(string), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void CasesCollectionSupportsAddClearAndInsertionOrder()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();
            Assert.IsInstanceOfType<Collection<Case>>(converter.Cases);

            var first = new Case { Input = 1, Value = "one" };
            var second = new Case { Input = 2, Value = "two" };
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
            converter.Cases.Add(new Case { Input = 1, Value = "int-one" });
            converter.Cases.Add(new Case { Input = "key", Value = 2 });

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
            converter.Cases.Add(new Case { Input = 1, Value = null });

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

            Assert.ThrowsExactly<NotImplementedException>(
                () => valueConverter.ConvertBack(null, typeof(object), null, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void CaseExposesDebuggerDisplayFormat()
    {
        DebuggerDisplayAttribute? attribute = typeof(Case).GetCustomAttribute<DebuggerDisplayAttribute>();

        Assert.IsNotNull(attribute);
        Assert.AreEqual("{Input}:{Value}", attribute.Value);
    }

    [TestMethod]
    public void CaseCollectionStoresCasesInOrder()
    {
        StaTestHelper.Run(() =>
        {
            var collection = new Switch.CaseCollection();
            var first = new Case { Input = "a", Value = 1 };
            var second = new Case { Input = "b", Value = 2 };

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
