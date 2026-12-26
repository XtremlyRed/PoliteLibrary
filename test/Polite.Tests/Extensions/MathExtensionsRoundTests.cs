namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for the rounding helpers in <see cref="MathExtensions"/>.
/// </summary>
[TestClass]
public sealed class MathExtensionsRoundTests
{
    [TestMethod]
    public void Round_Decimal_UsesDefaultsAndMidpointStrategies()
    {
        Assert.AreEqual(1.23m, 1.234m.Round());
        Assert.AreEqual(1.24m, 1.235m.Round());
        Assert.AreEqual(-1.24m, (-1.235m).Round());

        Assert.AreEqual(1.23m, 1.225m.Round(2, MidpointRounding.AwayFromZero));
        Assert.AreEqual(1.22m, 1.225m.Round(2, MidpointRounding.ToEven));
        Assert.AreEqual(-1.23m, (-1.225m).Round(2, MidpointRounding.AwayFromZero));
        Assert.AreEqual(-1.22m, (-1.225m).Round(2, MidpointRounding.ToEven));

        Assert.AreEqual(3m, 2.5m.Round(0, MidpointRounding.AwayFromZero));
        Assert.AreEqual(2m, 2.5m.Round(0, MidpointRounding.ToEven));
        Assert.AreEqual(4m, 3.5m.Round(0, MidpointRounding.ToEven));
        Assert.AreEqual(1.2m, 1.234m.Round(1));
    }

    [TestMethod]
    public void Round_Double_UsesDefaultsAndMidpointStrategies()
    {
        Assert.AreEqual(1.23d, 1.234d.Round());
        Assert.AreEqual(1.24d, 1.236d.Round());
        Assert.AreEqual(1.23d, 1.234d.Round(2, MidpointRounding.AwayFromZero));

        Assert.AreEqual(3d, 2.5d.Round(0, MidpointRounding.AwayFromZero));
        Assert.AreEqual(2d, 2.5d.Round(0, MidpointRounding.ToEven));
        Assert.AreEqual(4d, 3.5d.Round(0, MidpointRounding.ToEven));
        Assert.AreEqual(1.2d, 1.234d.Round(1));
    }

    [TestMethod]
    public void Round_Float_UsesDoublePrecisionAndMidpointStrategies()
    {
        Assert.AreEqual(1.23f, 1.234f.Round());
        Assert.AreEqual(1.24f, 1.236f.Round());
        Assert.AreEqual(1.23f, 1.234f.Round(2, MidpointRounding.AwayFromZero));

        Assert.AreEqual(3f, 2.5f.Round(0, MidpointRounding.AwayFromZero));
        Assert.AreEqual(2f, 2.5f.Round(0, MidpointRounding.ToEven));
        Assert.AreEqual(4f, 3.5f.Round(0, MidpointRounding.ToEven));
        Assert.AreEqual(1.2f, 1.234f.Round(1));
    }

    [TestMethod]
    public void Round_InvalidDecimals_ThrowsArgumentOutOfRangeException()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1.23m.Round(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1.23m.Round(29));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1.23d.Round(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1.23d.Round(16));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1.23f.Round(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 1.23f.Round(16));
    }
}
