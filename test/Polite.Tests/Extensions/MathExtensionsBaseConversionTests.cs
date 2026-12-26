namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="MathExtensions.BaseConversion(long, byte)"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsBaseConversionTests
{
    [TestMethod]
    [DataRow(10L, 10, "10")]
    [DataRow(255L, 16, "FF")]
    [DataRow(255L, 2, "11111111")]
    [DataRow(8L, 8, "10")]
    [DataRow(7L, 8, "7")]
    [DataRow(35L, 36, "Z")]
    [DataRow(36L, 36, "10")]
    [DataRow(123456789L, 16, "75BCD15")]
    [DataRow(1L, 2, "1")]
    [DataRow(31L, 2, "11111")]
    public void BaseConversion_ValidInput_ReturnsUppercaseDigits(long value, int targetBase, string expected)
    {
        Assert.AreEqual(expected, MathExtensions.BaseConversion(value, (byte)targetBase));
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    [DataRow(-100L)]
    [DataRow(long.MinValue)]
    public void BaseConversion_ZeroOrNegative_ReturnsEmptyString(long value)
    {
        Assert.AreEqual(string.Empty, MathExtensions.BaseConversion(value, 10));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(37)]
    [DataRow(100)]
    [DataRow(255)]
    public void BaseConversion_InvalidTargetBase_ThrowsArgumentException(int targetBase)
    {
        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() => MathExtensions.BaseConversion(10L, (byte)targetBase));

        Assert.AreEqual("target base must be 2 ~ 36", exception.Message);
    }
}
