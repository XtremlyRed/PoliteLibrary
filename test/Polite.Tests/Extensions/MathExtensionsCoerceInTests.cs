namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the range-clamping helpers in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsCoerceInTests
{
    [TestMethod]
    public void CoerceIn_IntegralTypes_ClampValuesToInclusiveRange()
    {
        Assert.AreEqual((byte)5, ((byte)5).CoerceIn(0, 10));
        Assert.AreEqual((byte)0, ((byte)0).CoerceIn(0, 10));
        Assert.AreEqual((byte)10, ((byte)20).CoerceIn(0, 10));
        Assert.AreEqual((byte)10, ((byte)5).CoerceIn(10, 20));

        Assert.AreEqual((short)5, ((short)5).CoerceIn(0, 10));
        Assert.AreEqual((short)0, ((short)(-5)).CoerceIn(0, 10));
        Assert.AreEqual((short)10, ((short)20).CoerceIn(0, 10));
        Assert.AreEqual((short)(-10), ((short)(-20)).CoerceIn(-10, 10));

        Assert.AreEqual(5, 5.CoerceIn(0, 10));
        Assert.AreEqual(0, (-5).CoerceIn(0, 10));
        Assert.AreEqual(10, 20.CoerceIn(0, 10));
        Assert.AreEqual(10, 5.CoerceIn(10, 20));

        Assert.AreEqual(5L, 5L.CoerceIn(0L, 10L));
        Assert.AreEqual(0L, (-5L).CoerceIn(0L, 10L));
        Assert.AreEqual(10L, 20L.CoerceIn(0L, 10L));
        Assert.AreEqual(long.MinValue, long.MinValue.CoerceIn(long.MinValue, long.MaxValue));
        Assert.AreEqual(long.MaxValue, long.MaxValue.CoerceIn(long.MinValue, long.MaxValue));

        Assert.AreEqual((sbyte)(-5), ((sbyte)(-5)).CoerceIn(-10, 10));
        Assert.AreEqual((sbyte)(-10), ((sbyte)(-20)).CoerceIn(-10, 10));
        Assert.AreEqual((sbyte)10, ((sbyte)20).CoerceIn(-10, 10));

        Assert.AreEqual((ushort)5, ((ushort)5).CoerceIn(0, 10));
        Assert.AreEqual((ushort)10, ((ushort)20).CoerceIn(0, 10));
        Assert.AreEqual((ushort)10, ((ushort)5).CoerceIn(10, 20));

        Assert.AreEqual(5u, 5u.CoerceIn(0u, 10u));
        Assert.AreEqual(10u, 20u.CoerceIn(0u, 10u));
        Assert.AreEqual(10u, 5u.CoerceIn(10u, 20u));

        Assert.AreEqual(5UL, 5UL.CoerceIn(0UL, 10UL));
        Assert.AreEqual(10UL, 20UL.CoerceIn(0UL, 10UL));
        Assert.AreEqual(10UL, 5UL.CoerceIn(10UL, 20UL));
    }

    [TestMethod]
    public void CoerceIn_FloatingPointTypes_ClampValuesToInclusiveRange()
    {
        Assert.AreEqual(5.5f, 5.5f.CoerceIn(0f, 10f));
        Assert.AreEqual(0f, (-1f).CoerceIn(0f, 10f));
        Assert.AreEqual(10f, 11f.CoerceIn(0f, 10f));
        Assert.AreEqual(0f, float.NegativeInfinity.CoerceIn(0f, 10f));
        Assert.AreEqual(10f, float.PositiveInfinity.CoerceIn(0f, 10f));
        Assert.IsTrue(float.IsNaN(float.NaN.CoerceIn(0f, 10f)));

        Assert.AreEqual(5.5d, 5.5d.CoerceIn(0d, 10d));
        Assert.AreEqual(0d, (-1d).CoerceIn(0d, 10d));
        Assert.AreEqual(10d, 11d.CoerceIn(0d, 10d));
        Assert.AreEqual(0d, double.NegativeInfinity.CoerceIn(0d, 10d));
        Assert.AreEqual(10d, double.PositiveInfinity.CoerceIn(0d, 10d));
        Assert.IsTrue(double.IsNaN(double.NaN.CoerceIn(0d, 10d)));
    }

    [TestMethod]
    public void CoerceIn_Decimal_ClampsValuesToInclusiveRange()
    {
        Assert.AreEqual(5.5m, 5.5m.CoerceIn(0m, 10m));
        Assert.AreEqual(0m, (-1m).CoerceIn(0m, 10m));
        Assert.AreEqual(10m, 11m.CoerceIn(0m, 10m));
        Assert.AreEqual(10m, 5m.CoerceIn(10m, 20m));
        Assert.AreEqual(0m, 0m.CoerceIn(0m, 10m));
        Assert.AreEqual(10m, 10m.CoerceIn(0m, 10m));
    }
}
