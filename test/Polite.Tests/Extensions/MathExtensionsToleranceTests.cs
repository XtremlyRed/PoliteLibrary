namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for tolerance-based comparisons in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsToleranceTests
{
    [TestMethod]
    public void IsCoerceZore_Double_UsesDefaultAndCustomTolerance()
    {
        Assert.IsTrue(0d.IsCoerceZore());
        Assert.IsTrue(0.0000005d.IsCoerceZore());
        Assert.IsTrue((-0.0000005d).IsCoerceZore());
        Assert.IsFalse(0.000002d.IsCoerceZore());
        Assert.IsFalse((-0.000002d).IsCoerceZore());

        Assert.IsTrue(0.005d.IsCoerceZore(2));
        Assert.IsFalse(0.02d.IsCoerceZore(2));
        Assert.IsTrue(0.05d.IsCoerceZore(1));
        Assert.IsFalse(0.2d.IsCoerceZore(1));
    }

    [TestMethod]
    public void IsCoerceZore_Float_UsesDefaultAndCustomTolerance()
    {
        Assert.IsTrue(0f.IsCoerceZore());
        Assert.IsTrue(0.0000005f.IsCoerceZore());
        Assert.IsTrue((-0.0000005f).IsCoerceZore());
        Assert.IsFalse(0.000002f.IsCoerceZore());
        Assert.IsFalse((-0.000002f).IsCoerceZore());

        Assert.IsTrue(0.005f.IsCoerceZore(2));
        Assert.IsFalse(0.02f.IsCoerceZore(2));
    }

    [TestMethod]
    public void IsCoerceZore_Decimal_UsesDefaultAndCustomTolerance()
    {
        Assert.IsTrue(0m.IsCoerceZore());
        Assert.IsTrue(0.0000005m.IsCoerceZore());
        Assert.IsTrue((-0.0000005m).IsCoerceZore());
        Assert.IsFalse(0.000002m.IsCoerceZore());
        Assert.IsFalse((-0.000002m).IsCoerceZore());

        Assert.IsTrue(0.005m.IsCoerceZore(2));
        Assert.IsFalse(0.02m.IsCoerceZore(2));
        Assert.IsTrue(0.05m.IsCoerceZore(1));
        Assert.IsFalse(0.2m.IsCoerceZore(1));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(-100)]
    public void IsCoerceZore_WhenDigitsAreNotPositive_ThrowsArgumentOutOfRangeException(int digits)
    {
        ArgumentOutOfRangeException doubleException = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 0d.IsCoerceZore(digits));
        ArgumentOutOfRangeException floatException = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 0f.IsCoerceZore(digits));
        ArgumentOutOfRangeException decimalException = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 0m.IsCoerceZore(digits));

        Assert.AreEqual("digits", doubleException.ParamName);
        Assert.AreEqual("digits", floatException.ParamName);
        Assert.AreEqual("digits", decimalException.ParamName);
    }

    [TestMethod]
    [DataRow(30)]
    [DataRow(31)]
    [DataRow(100)]
    public void IsCoerceZore_WhenDigitsExceedSupportedPrecision_ThrowsNotSupportedException(int digits)
    {
        NotSupportedException doubleException = Assert.ThrowsExactly<NotSupportedException>(() => 0d.IsCoerceZore(digits));
        NotSupportedException floatException = Assert.ThrowsExactly<NotSupportedException>(() => 0f.IsCoerceZore(digits));
        NotSupportedException decimalException = Assert.ThrowsExactly<NotSupportedException>(() => 0m.IsCoerceZore(digits));

        Assert.AreEqual("invalid digits", doubleException.Message);
        Assert.AreEqual("invalid digits", floatException.Message);
        Assert.AreEqual("invalid digits", decimalException.Message);
    }

    [TestMethod]
    public void CoerceEquals_Double_ComparesWithinTolerance()
    {
        Assert.IsTrue(1d.CoerceEquals(1d));
        Assert.IsTrue(1.0000005d.CoerceEquals(1d));
        Assert.IsTrue(0.9999995d.CoerceEquals(1d));
        Assert.IsFalse(1.000002d.CoerceEquals(1d));
        Assert.IsFalse(0.999998d.CoerceEquals(1d));

        Assert.IsTrue(1.005d.CoerceEquals(1d, 2));
        Assert.IsFalse(1.02d.CoerceEquals(1d, 2));
        Assert.IsTrue(1.05d.CoerceEquals(1d, 1));
        Assert.IsFalse(1.2d.CoerceEquals(1d, 1));
    }

    [TestMethod]
    public void CoerceEquals_Float_ComparesWithinTolerance()
    {
        Assert.IsTrue(1f.CoerceEquals(1f));
        Assert.IsTrue(1.0000005f.CoerceEquals(1f));
        Assert.IsTrue(0.9999995f.CoerceEquals(1f));
        Assert.IsFalse(1.000002f.CoerceEquals(1f));
        Assert.IsFalse(0.999998f.CoerceEquals(1f));

        Assert.IsTrue(1.005f.CoerceEquals(1f, 2));
        Assert.IsFalse(1.02f.CoerceEquals(1f, 2));
    }

    [TestMethod]
    public void CoerceEquals_Decimal_ComparesWithinTolerance()
    {
        Assert.IsTrue(1m.CoerceEquals(1m));
        Assert.IsTrue(1.0000005m.CoerceEquals(1m));
        Assert.IsTrue(0.9999995m.CoerceEquals(1m));
        Assert.IsFalse(1.000002m.CoerceEquals(1m));
        Assert.IsFalse(0.999998m.CoerceEquals(1m));

        Assert.IsTrue(1.005m.CoerceEquals(1m, 2));
        Assert.IsFalse(1.02m.CoerceEquals(1m, 2));
        Assert.IsTrue(1.05m.CoerceEquals(1m, 1));
        Assert.IsFalse(1.2m.CoerceEquals(1m, 1));
    }

    [TestMethod]
    public void CoerceEquals_WhenDigitsAreNotPositive_ThrowsArgumentOutOfRangeException()
    {
        ArgumentOutOfRangeException doubleException = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1d.CoerceEquals(1d, 0));
        ArgumentOutOfRangeException floatException = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1f.CoerceEquals(1f, -1));
        ArgumentOutOfRangeException decimalException = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1m.CoerceEquals(1m, 0));

        Assert.AreEqual("digits", doubleException.ParamName);
        Assert.AreEqual("digits", floatException.ParamName);
        Assert.AreEqual("digits", decimalException.ParamName);
    }

    [TestMethod]
    public void CoerceEquals_WhenDigitsExceedSupportedPrecision_ThrowsNotSupportedException()
    {
        Assert.ThrowsExactly<NotSupportedException>(() => 1d.CoerceEquals(1d, 30));
        Assert.ThrowsExactly<NotSupportedException>(() => 1f.CoerceEquals(1f, 30));
        Assert.ThrowsExactly<NotSupportedException>(() => 1m.CoerceEquals(1m, 30));
    }
}
