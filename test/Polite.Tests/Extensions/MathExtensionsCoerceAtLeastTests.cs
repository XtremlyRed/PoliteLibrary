namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="MathExtensions"/> lower-bound clamping helpers.
/// </summary>
[TestClass]
public sealed class MathExtensionsCoerceAtLeastTests
{
    [TestMethod]
    public void CoerceAtLeast_IntegralTypes_ReturnMinimumWhenInputIsBelowBound()
    {
        Assert.AreEqual((byte)10, ((byte)5).CoerceAtLeast(10));
        Assert.AreEqual((byte)10, ((byte)10).CoerceAtLeast(10));
        Assert.AreEqual((byte)15, ((byte)15).CoerceAtLeast(10));

        Assert.AreEqual((short)10, ((short)5).CoerceAtLeast(10));
        Assert.AreEqual((short)(-10), ((short)(-10)).CoerceAtLeast(-10));
        Assert.AreEqual((short)15, ((short)15).CoerceAtLeast(10));

        Assert.AreEqual(10, 5.CoerceAtLeast(10));
        Assert.AreEqual(10, 10.CoerceAtLeast(10));
        Assert.AreEqual(15, 15.CoerceAtLeast(10));

        Assert.AreEqual(10L, 5L.CoerceAtLeast(10L));
        Assert.AreEqual(10L, 10L.CoerceAtLeast(10L));
        Assert.AreEqual(long.MaxValue, long.MaxValue.CoerceAtLeast(0L));

        Assert.AreEqual((sbyte)(-5), ((sbyte)(-10)).CoerceAtLeast(-5));
        Assert.AreEqual((sbyte)(-5), ((sbyte)(-5)).CoerceAtLeast(-5));
        Assert.AreEqual((sbyte)0, ((sbyte)0).CoerceAtLeast(-5));

        Assert.AreEqual((ushort)10, ((ushort)5).CoerceAtLeast(10));
        Assert.AreEqual((ushort)10, ((ushort)10).CoerceAtLeast(10));
        Assert.AreEqual((ushort)15, ((ushort)15).CoerceAtLeast(10));

        Assert.AreEqual(10u, 5u.CoerceAtLeast(10u));
        Assert.AreEqual(10u, 10u.CoerceAtLeast(10u));
        Assert.AreEqual(15u, 15u.CoerceAtLeast(10u));

        Assert.AreEqual(10UL, 5UL.CoerceAtLeast(10UL));
        Assert.AreEqual(10UL, 10UL.CoerceAtLeast(10UL));
        Assert.AreEqual(15UL, 15UL.CoerceAtLeast(10UL));
    }

    [TestMethod]
    public void CoerceAtLeast_FloatingPointAndDecimalTypes_ReturnMinimumWhenBelowBound()
    {
        Assert.AreEqual(10f, 5f.CoerceAtLeast(10f));
        Assert.AreEqual(10f, 10f.CoerceAtLeast(10f));
        Assert.AreEqual(15f, 15f.CoerceAtLeast(10f));
        Assert.AreEqual(10f, float.NegativeInfinity.CoerceAtLeast(10f));
        Assert.IsTrue(float.IsNaN(float.NaN.CoerceAtLeast(10f)));

        Assert.AreEqual(10d, 5d.CoerceAtLeast(10d));
        Assert.AreEqual(10d, 10d.CoerceAtLeast(10d));
        Assert.AreEqual(15d, 15d.CoerceAtLeast(10d));
        Assert.AreEqual(10d, double.NegativeInfinity.CoerceAtLeast(10d));
        Assert.IsTrue(double.IsNaN(double.NaN.CoerceAtLeast(10d)));

        Assert.AreEqual(10m, 5m.CoerceAtLeast(10m));
        Assert.AreEqual(10m, 10m.CoerceAtLeast(10m));
        Assert.AreEqual(15m, 15m.CoerceAtLeast(10m));
    }
}
