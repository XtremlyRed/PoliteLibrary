namespace System;

/// <summary>
/// Provides extension methods that compute the first and last instant of the minute, hour, day, month, or year
/// containing a given <see cref="DateTime"/> value.
/// </summary>
/// <remarks>
/// Begin methods truncate the value to the start of the corresponding interval. End methods return the final
/// millisecond of that interval, matching the precision of <see cref="DateTime"/>.
/// </remarks>
public static class DateTimeExtensions
{
    /// <summary>
    /// Gets the start of the minute containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose minute boundary is calculated.</param>
    /// <returns>The same year, month, day, hour, and minute as <paramref name="d"/>, with seconds and milliseconds set to zero.</returns>
    public static DateTime GetMinuteBegin(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0);
    }

    /// <summary>
    /// Gets the end of the minute containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose minute boundary is calculated.</param>
    /// <returns>The final millisecond of the minute containing <paramref name="d"/>.</returns>
    public static DateTime GetMinuteEnd(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0).AddMinutes(1).AddMilliseconds(-1);
    }

    /// <summary>
    /// Gets the start of the hour containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose hour boundary is calculated.</param>
    /// <returns>The same date and hour as <paramref name="d"/>, with minutes, seconds, and milliseconds set to zero.</returns>
    public static DateTime GetHourBegin(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, d.Day, d.Hour, 0, 0);
    }

    /// <summary>
    /// Gets the end of the hour containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose hour boundary is calculated.</param>
    /// <returns>The final millisecond of the hour containing <paramref name="d"/>.</returns>
    public static DateTime GetHourEnd(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, d.Day, d.Hour, 0, 0).AddHours(1).AddMilliseconds(-1);
    }

    /// <summary>
    /// Gets the start of the calendar day containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose day boundary is calculated.</param>
    /// <returns>Midnight at the beginning of the day containing <paramref name="d"/>.</returns>
    public static DateTime GetDayBegin(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, d.Day);
    }

    /// <summary>
    /// Gets the end of the calendar day containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose day boundary is calculated.</param>
    /// <returns>The final millisecond of the day containing <paramref name="d"/>.</returns>
    public static DateTime GetDayEnd(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, d.Day).AddDays(1).AddMilliseconds(-1);
    }

    /// <summary>
    /// Gets the start of the month containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose month boundary is calculated.</param>
    /// <returns>Midnight on the first day of the month containing <paramref name="d"/>.</returns>
    public static DateTime GetMonthBegin(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, 1, 0, 0, 0);
    }

    /// <summary>
    /// Gets the end of the month containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose month boundary is calculated.</param>
    /// <returns>The final millisecond of the month containing <paramref name="d"/>.</returns>
    public static DateTime GetMonthEnd(this DateTime d)
    {
        return new DateTime(d.Year, d.Month, 1, 0, 0, 0).AddMonths(1).AddMilliseconds(-1);
    }

    /// <summary>
    /// Gets the start of the year containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose year boundary is calculated.</param>
    /// <returns>Midnight on January 1 of the year containing <paramref name="d"/>.</returns>
    public static DateTime GetYearBegin(this DateTime d)
    {
        return new DateTime(d.Year, 1, 1, 0, 0, 0);
    }

    /// <summary>
    /// Gets the end of the year containing <paramref name="d"/>.
    /// </summary>
    /// <param name="d">The date and time whose year boundary is calculated.</param>
    /// <returns>The final millisecond of the year containing <paramref name="d"/>.</returns>
    public static DateTime GetYearEnd(this DateTime d)
    {
        return new DateTime(d.Year, 1, 1, 0, 0, 0).AddYears(1).AddMilliseconds(-1);
    }
}
