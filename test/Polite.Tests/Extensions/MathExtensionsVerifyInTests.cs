namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the range-membership helpers in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsVerifyInTests
{
    [TestMethod]
    public void VerifyIn_IntegralTypes_RespectInclusiveAndExclusiveBounds()
    {
        Assert.IsTrue(5.VerifyIn(0, 10));
        Assert.IsTrue(0.VerifyIn(0, 10));
        Assert.IsTrue(10.VerifyIn(0, 10));
        Assert.IsFalse((-1).VerifyIn(0, 10));
        Assert.IsFalse(11.VerifyIn(0, 10));
        Assert.IsFalse(0.VerifyIn(0, 10, false));
        Assert.IsFalse(10.VerifyIn(0, 10, false));
        Assert.IsTrue(5.VerifyIn(0, 10, false));
        Assert.IsFalse(5.VerifyIn(10, 0));

        Assert.IsTrue(((short)5).VerifyIn(0, 10));
        Assert.IsTrue(((short)0).VerifyIn(0, 10));
        Assert.IsFalse(((short)(-1)).VerifyIn(0, 10));
        Assert.IsFalse(((short)0).VerifyIn(0, 10, false));

        Assert.IsTrue(((byte)5).VerifyIn(0, 10));
        Assert.IsTrue(((byte)10).VerifyIn(0, 10));
        Assert.IsFalse(((byte)11).VerifyIn(0, 10));
        Assert.IsFalse(((byte)10).VerifyIn(0, 10, false));

        Assert.IsTrue(((sbyte)(-5)).VerifyIn(-10, 10));
        Assert.IsFalse(((sbyte)(-10)).VerifyIn(-10, 10, false));
        Assert.IsFalse(((sbyte)11).VerifyIn(-10, 10));

        Assert.IsTrue(((ushort)5).VerifyIn(0, 10));
        Assert.IsFalse(((ushort)10).VerifyIn(0, 10, false));

        Assert.IsTrue(5u.VerifyIn(0u, 10u));
        Assert.IsFalse(10u.VerifyIn(0u, 10u, false));
        Assert.IsFalse(11u.VerifyIn(0u, 10u));

        Assert.IsTrue(5UL.VerifyIn(0UL, 10UL));
        Assert.IsFalse(10UL.VerifyIn(0UL, 10UL, false));
        Assert.IsFalse(11UL.VerifyIn(0UL, 10UL));
    }

    [TestMethod]
    public void VerifyIn_FloatingPointAndDecimalTypes_RespectInclusiveAndExclusiveBounds()
    {
        Assert.IsTrue(5d.VerifyIn(0d, 10d));
        Assert.IsTrue(0d.VerifyIn(0d, 10d));
        Assert.IsTrue(10d.VerifyIn(0d, 10d));
        Assert.IsFalse((-0.1d).VerifyIn(0d, 10d));
        Assert.IsFalse(10.1d.VerifyIn(0d, 10d));
        Assert.IsFalse(0d.VerifyIn(0d, 10d, false));
        Assert.IsTrue(5d.VerifyIn(0d, 10d, false));
        Assert.IsFalse(5d.VerifyIn(10d, 0d));

        Assert.IsTrue(5f.VerifyIn(0f, 10f));
        Assert.IsTrue(0f.VerifyIn(0f, 10f));
        Assert.IsFalse(10f.VerifyIn(0f, 10f, false));
        Assert.IsTrue(5f.VerifyIn(0f, 10f, false));
        Assert.IsFalse(11f.VerifyIn(0f, 10f));

        Assert.IsTrue(5m.VerifyIn(0m, 10m));
        Assert.IsTrue(0m.VerifyIn(0m, 10m));
        Assert.IsTrue(10m.VerifyIn(0m, 10m));
        Assert.IsFalse(10m.VerifyIn(0m, 10m, false));
        Assert.IsTrue(5m.VerifyIn(0m, 10m, false));
        Assert.IsFalse((-0.1m).VerifyIn(0m, 10m));
        Assert.IsFalse(5m.VerifyIn(10m, 0m));
    }
}
