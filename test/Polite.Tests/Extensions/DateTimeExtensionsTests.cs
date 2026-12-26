namespace Polite.Tests.Extensions;

/// <summary>
/// Unit tests for <see cref="DateTimeExtensions"/>.
/// </summary>
[TestClass]
public sealed class DateTimeExtensionsTests
{
    [TestMethod]
    public void GetMinuteBegin_TruncatesSecondsAndMilliseconds()
    {
        DateTime value = new(2024, 5, 17, 13, 42, 59, 987);

        DateTime result = value.GetMinuteBegin();

        Assert.AreEqual(new DateTime(2024, 5, 17, 13, 42, 0), result);
    }

    [TestMethod]
    public void GetMinuteEnd_ReturnsFinalMillisecondOfMinute()
    {
        DateTime value = new(2024, 5, 17, 13, 42, 0, 0);

        DateTime result = value.GetMinuteEnd();

        Assert.AreEqual(new DateTime(2024, 5, 17, 13, 42, 59, 999), result);
    }

    [TestMethod]
    public void GetMinuteEnd_AtLastMinuteOfDay_RollsOverToNextDay()
    {
        DateTime value = new(2024, 12, 31, 23, 59, 15);

        DateTime result = value.GetMinuteEnd();

        Assert.AreEqual(new DateTime(2024, 12, 31, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2025, 1, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetMinuteBegin_IsIdempotent()
    {
        DateTime value = new(2024, 2, 29, 23, 59, 59, 999);

        DateTime first = value.GetMinuteBegin();

        Assert.AreEqual(first, first.GetMinuteBegin());
        Assert.AreEqual(value, value.GetMinuteEnd());
        Assert.AreEqual(first, value.GetMinuteEnd().GetMinuteBegin());
    }

    [TestMethod]
    public void GetHourBegin_TruncatesMinutesSecondsAndMilliseconds()
    {
        DateTime value = new(2024, 5, 17, 13, 59, 59, 999);

        DateTime result = value.GetHourBegin();

        Assert.AreEqual(new DateTime(2024, 5, 17, 13, 0, 0), result);
    }

    [TestMethod]
    public void GetHourEnd_ReturnsFinalMillisecondOfHour()
    {
        DateTime value = new(2024, 5, 17, 13, 0, 0);

        DateTime result = value.GetHourEnd();

        Assert.AreEqual(new DateTime(2024, 5, 17, 13, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2024, 5, 17, 14, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetHourEnd_AtLastHourOfYear_RollsOverToNextYear()
    {
        DateTime value = new(2024, 12, 31, 23, 15, 0);

        DateTime result = value.GetHourEnd();

        Assert.AreEqual(new DateTime(2024, 12, 31, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2025, 1, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetDayBegin_ReturnsMidnightOfSameDay()
    {
        DateTime value = new(2024, 7, 4, 18, 30, 45, 123);

        DateTime result = value.GetDayBegin();

        Assert.AreEqual(new DateTime(2024, 7, 4, 0, 0, 0), result);
    }

    [TestMethod]
    public void GetDayEnd_ReturnsFinalMillisecondOfDay()
    {
        DateTime value = new(2024, 7, 4, 0, 0, 0);

        DateTime result = value.GetDayEnd();

        Assert.AreEqual(new DateTime(2024, 7, 4, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2024, 7, 5, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetDayEnd_OnLeapDay_EndsOnFebruary29()
    {
        DateTime value = new(2024, 2, 29, 12, 0, 0);

        DateTime result = value.GetDayEnd();

        Assert.AreEqual(new DateTime(2024, 2, 29, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2024, 3, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetDayEnd_OnNonLeapFebruary_EndsOnFebruary28()
    {
        DateTime value = new(2023, 2, 28, 12, 0, 0);

        DateTime result = value.GetDayEnd();

        Assert.AreEqual(new DateTime(2023, 2, 28, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2023, 3, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetMonthBegin_ReturnsFirstDayOfMonthAtMidnight()
    {
        DateTime value = new(2024, 8, 19, 23, 59, 59, 999);

        DateTime result = value.GetMonthBegin();

        Assert.AreEqual(new DateTime(2024, 8, 1, 0, 0, 0), result);
    }

    [TestMethod]
    public void GetMonthEnd_ForThirtyOneDayMonth_ReturnsMonthLastMillisecond()
    {
        DateTime value = new(2024, 1, 15);

        DateTime result = value.GetMonthEnd();

        Assert.AreEqual(new DateTime(2024, 1, 31, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2024, 2, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetMonthEnd_ForThirtyDayMonth_ReturnsMonthLastMillisecond()
    {
        DateTime value = new(2024, 4, 1);

        DateTime result = value.GetMonthEnd();

        Assert.AreEqual(new DateTime(2024, 4, 30, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2024, 5, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetMonthEnd_ForLeapFebruary_EndsOnFebruary29()
    {
        DateTime value = new(2024, 2, 10);

        DateTime result = value.GetMonthEnd();

        Assert.AreEqual(new DateTime(2024, 2, 29, 23, 59, 59, 999), result);
    }

    [TestMethod]
    public void GetMonthEnd_ForNonLeapFebruary_EndsOnFebruary28()
    {
        DateTime value = new(2023, 2, 10);

        DateTime result = value.GetMonthEnd();

        Assert.AreEqual(new DateTime(2023, 2, 28, 23, 59, 59, 999), result);
    }

    [TestMethod]
    public void GetMonthEnd_InDecember_RollsOverToNextYear()
    {
        DateTime value = new(2024, 12, 1);

        DateTime result = value.GetMonthEnd();

        Assert.AreEqual(new DateTime(2024, 12, 31, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2025, 1, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void GetYearBegin_ReturnsJanuaryFirstAtMidnight()
    {
        DateTime value = new(2024, 12, 31, 23, 59, 59, 999);

        DateTime result = value.GetYearBegin();

        Assert.AreEqual(new DateTime(2024, 1, 1, 0, 0, 0), result);
    }

    [TestMethod]
    public void GetYearEnd_ReturnsFinalMillisecondOfYear()
    {
        DateTime value = new(2024, 6, 15);

        DateTime result = value.GetYearEnd();

        Assert.AreEqual(new DateTime(2024, 12, 31, 23, 59, 59, 999), result);
        Assert.AreEqual(new DateTime(2025, 1, 1, 0, 0, 0), result.AddMilliseconds(1));
    }

    [TestMethod]
    public void BoundaryMethods_WhenInputIsUtcOrLocal_ReturnUnspecifiedKind()
    {
        DateTime utc = new(2024, 6, 15, 10, 20, 30, DateTimeKind.Utc);
        DateTime local = new(2024, 6, 15, 10, 20, 30, DateTimeKind.Local);

        Assert.AreEqual(DateTimeKind.Unspecified, utc.GetMinuteBegin().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, utc.GetHourEnd().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, utc.GetDayBegin().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, utc.GetMonthEnd().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, utc.GetYearEnd().Kind);

        Assert.AreEqual(DateTimeKind.Unspecified, local.GetMinuteEnd().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, local.GetHourBegin().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, local.GetDayEnd().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, local.GetMonthBegin().Kind);
        Assert.AreEqual(DateTimeKind.Unspecified, local.GetYearBegin().Kind);
    }

    [TestMethod]
    public void BoundaryPairs_AreContiguousIntervals()
    {
        DateTime value = new(2024, 11, 30, 22, 15, 30, 500);

        Assert.AreEqual(value.GetMinuteEnd().AddMilliseconds(1), value.AddMinutes(1).GetMinuteBegin());
        Assert.AreEqual(value.GetHourEnd().AddMilliseconds(1), value.AddHours(1).GetHourBegin());
        Assert.AreEqual(value.GetDayEnd().AddMilliseconds(1), value.AddDays(1).GetDayBegin());
        Assert.AreEqual(value.GetMonthEnd().AddMilliseconds(1), value.AddMonths(1).GetMonthBegin());
        Assert.AreEqual(value.GetYearEnd().AddMilliseconds(1), value.AddYears(1).GetYearBegin());
    }
}
