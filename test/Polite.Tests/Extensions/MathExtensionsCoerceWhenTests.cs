namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the conditional value selection helpers in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsCoerceWhenTests
{
    [TestMethod]
    public void CoerceWhen_AllSupportedTypes_SelectValueByCondition()
    {
        Assert.AreEqual((byte)1, ((byte)1).CoerceWhen(true, (byte)2));
        Assert.AreEqual((byte)2, ((byte)1).CoerceWhen(false, (byte)2));

        Assert.AreEqual((short)1, ((short)1).CoerceWhen(true, (short)2));
        Assert.AreEqual((short)2, ((short)1).CoerceWhen(false, (short)2));

        Assert.AreEqual(1, 1.CoerceWhen(true, 2));
        Assert.AreEqual(2, 1.CoerceWhen(false, 2));

        Assert.AreEqual(1L, 1L.CoerceWhen(true, 2L));
        Assert.AreEqual(2L, 1L.CoerceWhen(false, 2L));

        Assert.AreEqual(1f, 1f.CoerceWhen(true, 2f));
        Assert.AreEqual(2f, 1f.CoerceWhen(false, 2f));

        Assert.AreEqual(1d, 1d.CoerceWhen(true, 2d));
        Assert.AreEqual(2d, 1d.CoerceWhen(false, 2d));

        Assert.AreEqual(1m, 1m.CoerceWhen(true, 2m));
        Assert.AreEqual(2m, 1m.CoerceWhen(false, 2m));

        Assert.AreEqual((sbyte)1, ((sbyte)1).CoerceWhen(true, (sbyte)2));
        Assert.AreEqual((sbyte)2, ((sbyte)1).CoerceWhen(false, (sbyte)2));

        Assert.AreEqual((ushort)1, ((ushort)1).CoerceWhen(true, (ushort)2));
        Assert.AreEqual((ushort)2, ((ushort)1).CoerceWhen(false, (ushort)2));

        Assert.AreEqual(1u, 1u.CoerceWhen(true, 2u));
        Assert.AreEqual(2u, 1u.CoerceWhen(false, 2u));

        Assert.AreEqual(1UL, 1UL.CoerceWhen(true, 2UL));
        Assert.AreEqual(2UL, 1UL.CoerceWhen(false, 2UL));
    }
}
