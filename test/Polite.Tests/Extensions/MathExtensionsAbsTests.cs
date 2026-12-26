namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the absolute-value helpers in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsAbsTests
{
    [TestMethod]
    public void Abs_IntegralTypes_ReturnNonNegativeMagnitude()
    {
        Assert.AreEqual((short)5, ((short)(-5)).Abs());
        Assert.AreEqual((short)5, ((short)5).Abs());
        Assert.AreEqual((short)0, ((short)0).Abs());

        Assert.AreEqual((sbyte)5, ((sbyte)(-5)).Abs());
        Assert.AreEqual((sbyte)5, ((sbyte)5).Abs());

        Assert.AreEqual(5, (-5).Abs());
        Assert.AreEqual(5, 5.Abs());
        Assert.AreEqual(0, 0.Abs());

        Assert.AreEqual(5L, (-5L).Abs());
        Assert.AreEqual(5L, 5L.Abs());
        Assert.AreEqual(long.MaxValue, long.MaxValue.Abs());
    }

    [TestMethod]
    public void Abs_IntegralMinValues_ThrowOverflowException()
    {
        Assert.ThrowsExactly<OverflowException>(() => short.MinValue.Abs());
        Assert.ThrowsExactly<OverflowException>(() => sbyte.MinValue.Abs());
        Assert.ThrowsExactly<OverflowException>(() => int.MinValue.Abs());
        Assert.ThrowsExactly<OverflowException>(() => long.MinValue.Abs());
    }

    [TestMethod]
    public void Abs_FloatingPointAndDecimalTypes_ReturnNonNegativeMagnitude()
    {
        Assert.AreEqual(1.5f, (-1.5f).Abs());
        Assert.AreEqual(1.5f, 1.5f.Abs());
        Assert.AreEqual(0f, 0f.Abs());
        Assert.IsTrue(float.IsNaN(float.NaN.Abs()));
        Assert.AreEqual(float.PositiveInfinity, float.NegativeInfinity.Abs());

        Assert.AreEqual(1.5d, (-1.5d).Abs());
        Assert.AreEqual(1.5d, 1.5d.Abs());
        Assert.AreEqual(0d, 0d.Abs());
        Assert.IsTrue(double.IsNaN(double.NaN.Abs()));
        Assert.AreEqual(double.PositiveInfinity, double.NegativeInfinity.Abs());

        Assert.AreEqual(1.5m, (-1.5m).Abs());
        Assert.AreEqual(1.5m, 1.5m.Abs());
        Assert.AreEqual(0m, 0m.Abs());
        Assert.AreEqual(decimal.MaxValue, decimal.MinValue.Abs());
    }
}
