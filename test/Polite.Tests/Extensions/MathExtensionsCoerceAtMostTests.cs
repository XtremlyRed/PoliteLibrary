namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="MathExtensions"/> upper-bound clamping helpers.
/// </summary>
[TestClass]
public sealed class MathExtensionsCoerceAtMostTests
{
    [TestMethod]
    public void CoerceAtMost_IntegralTypes_ReturnMaximumWhenInputIsAboveBound()
    {
        Assert.AreEqual((byte)10, ((byte)20).CoerceAtMost(10));
        Assert.AreEqual((byte)10, ((byte)10).CoerceAtMost(10));
        Assert.AreEqual((byte)5, ((byte)5).CoerceAtMost(10));

        Assert.AreEqual((short)10, ((short)20).CoerceAtMost(10));
        Assert.AreEqual((short)10, ((short)10).CoerceAtMost(10));
        Assert.AreEqual((short)(-5), ((short)(-5)).CoerceAtMost(10));
        Assert.AreEqual((short)(-20), ((short)(-20)).CoerceAtMost(-10));
        Assert.AreEqual((short)(-10), ((short)(-5)).CoerceAtMost(-10));

        Assert.AreEqual(10, 20.CoerceAtMost(10));
        Assert.AreEqual(10, 10.CoerceAtMost(10));
        Assert.AreEqual(5, 5.CoerceAtMost(10));

        Assert.AreEqual(10L, 20L.CoerceAtMost(10L));
        Assert.AreEqual(10L, 10L.CoerceAtMost(10L));
        Assert.AreEqual(long.MinValue, long.MinValue.CoerceAtMost(0L));

        Assert.AreEqual((sbyte)10, ((sbyte)20).CoerceAtMost(10));
        Assert.AreEqual((sbyte)10, ((sbyte)10).CoerceAtMost(10));
        Assert.AreEqual((sbyte)(-5), ((sbyte)(-5)).CoerceAtMost(10));

        Assert.AreEqual((ushort)10, ((ushort)20).CoerceAtMost(10));
        Assert.AreEqual((ushort)10, ((ushort)10).CoerceAtMost(10));
        Assert.AreEqual((ushort)5, ((ushort)5).CoerceAtMost(10));

        Assert.AreEqual(10u, 20u.CoerceAtMost(10u));
        Assert.AreEqual(10u, 10u.CoerceAtMost(10u));
        Assert.AreEqual(5u, 5u.CoerceAtMost(10u));

        Assert.AreEqual(10UL, 20UL.CoerceAtMost(10UL));
        Assert.AreEqual(10UL, 10UL.CoerceAtMost(10UL));
        Assert.AreEqual(5UL, 5UL.CoerceAtMost(10UL));
    }

    [TestMethod]
    public void CoerceAtMost_FloatingPointAndDecimalTypes_ReturnMaximumWhenAboveBound()
    {
        Assert.AreEqual(10f, 20f.CoerceAtMost(10f));
        Assert.AreEqual(10f, 10f.CoerceAtMost(10f));
        Assert.AreEqual(5f, 5f.CoerceAtMost(10f));
        Assert.AreEqual(10f, float.PositiveInfinity.CoerceAtMost(10f));
        Assert.IsTrue(float.IsNaN(float.NaN.CoerceAtMost(10f)));

        Assert.AreEqual(10d, 20d.CoerceAtMost(10d));
        Assert.AreEqual(10d, 10d.CoerceAtMost(10d));
        Assert.AreEqual(5d, 5d.CoerceAtMost(10d));
        Assert.AreEqual(10d, double.PositiveInfinity.CoerceAtMost(10d));
        Assert.IsTrue(double.IsNaN(double.NaN.CoerceAtMost(10d)));

        Assert.AreEqual(10m, 20m.CoerceAtMost(10m));
        Assert.AreEqual(10m, 10m.CoerceAtMost(10m));
        Assert.AreEqual(5m, 5m.CoerceAtMost(10m));
    }
}
