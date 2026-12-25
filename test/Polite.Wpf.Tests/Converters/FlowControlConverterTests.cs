using System.Globalization;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class IfConverterTests
{
    [TestMethod]
    public void TrueAndFalsePropertiesDefaultToNullAndCanBeSet()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();

            Assert.IsNull(converter.True);
            Assert.IsNull(converter.False);

            converter.True = "yes";
            converter.False = "no";

            Assert.AreEqual("yes", converter.True);
            Assert.AreEqual("no", converter.False);
        });
    }

    [TestMethod]
    public void ConvertReturnsTrueValueForTrueInput()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If { True = "yes", False = "no" };

            object? result = ((IValueConverter)converter).Convert(true, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.AreEqual("yes", result);
        });
    }

    [TestMethod]
    public void ConvertReturnsFalseValueForFalseInput()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If { True = "yes", False = "no" };

            object? result = ((IValueConverter)converter).Convert(false, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.AreEqual("no", result);
        });
    }

    [TestMethod]
    public void ConvertReturnsNullWhenSelectedValueIsNotSet()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();
            IValueConverter valueConverter = converter;

            Assert.IsNull(valueConverter.Convert(true, typeof(object), null!, CultureInfo.InvariantCulture));
            Assert.IsNull(valueConverter.Convert(false, typeof(object), null!, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If { True = 1, False = 0 };
            var culture = CultureInfo.GetCultureInfo("fr-FR");

            object? result = ((IValueConverter)converter).Convert(true, typeof(DateTime), new object(), culture);

            Assert.AreEqual(1, result);
        });
    }

    [TestMethod]
    public void ConvertThrowsNotSupportedExceptionForNonBooleanInput()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If { True = true, False = false };

            NotSupportedException exception = Assert.ThrowsExactly<NotSupportedException>(
                () => ((IValueConverter)converter).Convert("true", typeof(bool), null!, CultureInfo.InvariantCulture));

            StringAssert.Contains(exception.Message, "invalid binding value type,must System.Boolean");
        });
    }

    [TestMethod]
    public void ConvertThrowsNotSupportedExceptionForNullInput()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();

            Assert.ThrowsExactly<NotSupportedException>(
                () => ((IValueConverter)converter).Convert(null!, typeof(bool), null!, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void ConvertBackThrowsNotImplementedException()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new If();

            Assert.ThrowsExactly<NotImplementedException>(
                () => ((IValueConverter)converter).ConvertBack(true, typeof(bool), null!, CultureInfo.InvariantCulture));
        });
    }
}

[TestClass]
public sealed class SwitchConverterTests
{
    [TestMethod]
    public void CasesDefaultsToEmptyCollection()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();

            Assert.IsNotNull(converter.Cases);
            Assert.AreEqual(0, converter.Cases.Count);
        });
    }

    [TestMethod]
    public void DefaultValueDefaultsToNullAndCanBeSet()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();

            Assert.IsNull(converter.DefaultValue);

            converter.DefaultValue = "default";

            Assert.AreEqual("default", converter.DefaultValue);
        });
    }

    [TestMethod]
    public void ConvertReturnsValueForFirstMatchingCase()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch
            {
                DefaultValue = "default",
            };
            converter.Cases.Add(new Case { Input = 1, Value = "one" });
            converter.Cases.Add(new Case { Input = 2, Value = "two" });
            converter.Cases.Add(new Case { Input = 2, Value = "second two" });

            object? result = ((IValueConverter)converter).Convert(2, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.AreEqual("two", result);
        });
    }

    [TestMethod]
    public void ConvertReturnsDefaultValueWhenNoCaseMatches()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch
            {
                DefaultValue = "default",
            };
            converter.Cases.Add(new Case { Input = 1, Value = "one" });

            object? result = ((IValueConverter)converter).Convert(3, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.AreEqual("default", result);
        });
    }

    [TestMethod]
    public void ConvertMatchesNullInputAgainstNullCaseInput()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch
            {
                DefaultValue = "default",
            };
            converter.Cases.Add(new Case { Input = null, Value = "null case" });

            object? result = ((IValueConverter)converter).Convert(null!, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.AreEqual("null case", result);
        });
    }

    [TestMethod]
    public void ConvertReturnsDefaultValueForNullInputWhenNoNullCaseExists()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch
            {
                DefaultValue = "default",
            };
            converter.Cases.Add(new Case { Input = 1, Value = "one" });

            object? result = ((IValueConverter)converter).Convert(null!, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.AreEqual("default", result);
        });
    }

    [TestMethod]
    public void ConvertReturnsNullWhenDefaultValueIsNotSet()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();
            converter.Cases.Add(new Case { Input = 1, Value = "one" });

            object? result = ((IValueConverter)converter).Convert(2, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.IsNull(result);
        });
    }

    [TestMethod]
    public void ConvertReturnsNullWhenMatchingCaseValueIsNotSet()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();
            converter.Cases.Add(new Case { Input = 1 });

            object? result = ((IValueConverter)converter).Convert(1, typeof(string), null!, CultureInfo.InvariantCulture);

            Assert.IsNull(result);
        });
    }

    [TestMethod]
    public void ConvertMatchesUsingHashCodeEquality()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch
            {
                DefaultValue = "default",
            };
            converter.Cases.Add(new Case { Input = "abc", Value = "string case" });

            object? result = ((IValueConverter)converter).Convert(
                new string(new[] { 'a', 'b', 'c' }),
                typeof(string),
                null!,
                CultureInfo.InvariantCulture);

            Assert.AreEqual("string case", result);
        });
    }

    [TestMethod]
    public void ConvertIgnoresTargetTypeParameterAndCulture()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch
            {
                DefaultValue = "default",
            };
            converter.Cases.Add(new Case { Input = 1, Value = "one" });

            object? result = ((IValueConverter)converter).Convert(
                1,
                typeof(DateTime),
                new object(),
                CultureInfo.GetCultureInfo("de-DE"));

            Assert.AreEqual("one", result);
        });
    }

    [TestMethod]
    public void ConvertBackThrowsNotImplementedException()
    {
        StaTestHelper.Run(() =>
        {
            var converter = new Switch();

            Assert.ThrowsExactly<NotImplementedException>(
                () => ((IValueConverter)converter).ConvertBack("one", typeof(int), null!, CultureInfo.InvariantCulture));
        });
    }

    [TestMethod]
    public void CaseInputAndValueDefaultToNullAndCanBeSet()
    {
        StaTestHelper.Run(() =>
        {
            var item = new Case();

            Assert.IsNull(item.Input);
            Assert.IsNull(item.Value);

            item.Input = 42;
            item.Value = "answer";

            Assert.AreEqual(42, item.Input);
            Assert.AreEqual("answer", item.Value);
        });
    }
}
