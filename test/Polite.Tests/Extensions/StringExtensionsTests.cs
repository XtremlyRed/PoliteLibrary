namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="StringExtensions"/>.
/// </summary>
[TestClass]
public sealed class StringExtensionsTests
{
    [TestMethod]
    [DataRow(null, true)]
    [DataRow("", true)]
    [DataRow(" ", true)]
    [DataRow("\t\r\n", true)]
    [DataRow("\u00A0", true)]
    [DataRow("a", false)]
    [DataRow(" a ", false)]
    [DataRow("\0", false)]
    public void IsNullOrWhiteSpace_ReturnsExpectedResult(string? value, bool expected)
    {
        Assert.AreEqual(expected, value.IsNullOrWhiteSpace());
    }

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("", false)]
    [DataRow(" ", false)]
    [DataRow("\t\r\n", false)]
    [DataRow("\u00A0", false)]
    [DataRow("a", true)]
    [DataRow(" a ", true)]
    [DataRow("\0", true)]
    public void IsNotNullOrWhiteSpace_ReturnsExpectedResult(string? value, bool expected)
    {
        Assert.AreEqual(expected, value.IsNotNullOrWhiteSpace());
    }

    [TestMethod]
    [DataRow(null, true)]
    [DataRow("", true)]
    [DataRow(" ", false)]
    [DataRow("\t", false)]
    [DataRow("a", false)]
    public void IsNullOrEmpty_ReturnsExpectedResult(string? value, bool expected)
    {
        Assert.AreEqual(expected, value.IsNullOrEmpty());
    }

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("", false)]
    [DataRow(" ", true)]
    [DataRow("\t", true)]
    [DataRow("a", true)]
    public void IsNotNullOrEmpty_ReturnsExpectedResult(string? value, bool expected)
    {
        Assert.AreEqual(expected, value.IsNotNullOrEmpty());
    }

    [TestMethod]
    public void NullChecks_AreMutuallyExclusivePairs()
    {
        string?[] values = [null, string.Empty, " ", "a", "\t\r\n", "\0"];

        foreach (string? value in values)
        {
            Assert.AreNotEqual(value.IsNullOrWhiteSpace(), value.IsNotNullOrWhiteSpace());
            Assert.AreNotEqual(value.IsNullOrEmpty(), value.IsNotNullOrEmpty());
        }
    }
}
