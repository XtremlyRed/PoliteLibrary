namespace Polite.Tests.Logger;

/// <summary>
/// Verifies the numeric ordering and membership of <see cref="LoggerLevel"/>.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class LoggerLevelTests
{
    [TestMethod]
    public void LevelsUseDocumentedPowerOfTwoValues()
    {
        Assert.AreEqual(1, (int)LoggerLevel.Trace);
        Assert.AreEqual(2, (int)LoggerLevel.Debug);
        Assert.AreEqual(4, (int)LoggerLevel.Info);
        Assert.AreEqual(8, (int)LoggerLevel.Warn);
        Assert.AreEqual(16, (int)LoggerLevel.Error);
        Assert.AreEqual(32, (int)LoggerLevel.Fatal);
    }

    [TestMethod]
    public void LevelsAreStrictlyIncreasingInSeverityOrder()
    {
        LoggerLevel[] ordered = [LoggerLevel.Trace, LoggerLevel.Debug, LoggerLevel.Info, LoggerLevel.Warn, LoggerLevel.Error, LoggerLevel.Fatal];

        for (int i = 1; i < ordered.Length; i++)
        {
            Assert.IsTrue((int)ordered[i] > (int)ordered[i - 1], $"{ordered[i]} should be greater than {ordered[i - 1]}.");
        }
    }

    [TestMethod]
    public void EnumDeclaresOnlyTheDocumentedMembers()
    {
        string[] expected = ["Trace", "Debug", "Info", "Warn", "Error", "Fatal"];

        CollectionAssert.AreEqual(expected, Enum.GetNames<LoggerLevel>());
    }

    [TestMethod]
    public void DefaultValueIsNotADefinedLevel()
    {
        Assert.IsFalse(Enum.IsDefined(default(LoggerLevel)));
    }
}
