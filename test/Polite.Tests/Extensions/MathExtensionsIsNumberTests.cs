namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the numeric value detection helpers in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsIsNumberTests
{
    [TestMethod]
    public void IsNumber_WithDoubleOutput_ConvertsAllSupportedNumericTypes()
    {
        AssertNumeric((sbyte)(-5), -5d);
        AssertNumeric((byte)200, 200d);
        AssertNumeric((short)(-300), -300d);
        AssertNumeric((ushort)60000, 60000d);
        AssertNumeric(-123456, -123456d);
        AssertNumeric(4_000_000_000u, 4_000_000_000d);
        AssertNumeric(-9_000_000_000L, -9_000_000_000d);
        AssertNumeric(18_000_000_000UL, 18_000_000_000d);
        AssertNumeric(1.5f, 1.5d);
        AssertNumeric(2.25d, 2.25d);
        AssertNumeric(3.75m, 3.75d);
        AssertNumeric(0, 0d);
        AssertNumeric(0m, 0d);

        static void AssertNumeric(object value, double expected)
        {
            Assert.IsTrue(value.IsNumber(out double actual));
            Assert.AreEqual(expected, actual);
        }
    }

    [TestMethod]
    public void IsNumber_WithDoubleOutput_NonNumericValuesReturnFalseAndZero()
    {
        object[] values = ["123", true, '1', Guid.NewGuid(), DateTime.UtcNow, DayOfWeek.Monday, new object(), new[] { 1 }];

        foreach (object value in values)
        {
            Assert.IsFalse(value.IsNumber(out double actual), $"Expected '{value}' to be non-numeric.");
            Assert.AreEqual(0d, actual);
        }
    }

    [TestMethod]
    public void IsNumber_WithDoubleOutput_NullReturnsFalseAndZero()
    {
        object? value = null;

        Assert.IsFalse(value.IsNumber(out double actual));
        Assert.AreEqual(0d, actual);
    }

    [TestMethod]
    public void IsNumber_WithoutOutput_ReturnsTrueForSupportedTypesAndFalseOtherwise()
    {
        object[] numericValues = [(sbyte)(-5), (byte)200, (short)(-300), (ushort)60000, -123456, 400u, -900L, 18UL, 1.5f, 2.25d, 3.75m];
        foreach (object value in numericValues)
        {
            Assert.IsTrue(value.IsNumber(), $"Expected '{value}' to be numeric.");
        }

        object boxedNullable = (int?)5;
        Assert.IsTrue(boxedNullable.IsNumber());

        object?[] nonNumericValues = [null, "123", true, '1', Guid.NewGuid(), DateTime.UtcNow, DayOfWeek.Monday, new object(), new[] { 1 }];
        foreach (object? value in nonNumericValues)
        {
            Assert.IsFalse(value!.IsNumber(), $"Expected '{value ?? "null"}' to be non-numeric.");
        }
    }
}
