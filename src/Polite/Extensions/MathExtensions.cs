using System.Collections.ObjectModel;

namespace System;

/// <summary>
/// Provides numeric helper extensions for tolerance-based comparisons, clamping, conditional selection, range checks,
/// absolute values, rounding, base conversion, and numeric type inspection.
/// </summary>
public static partial class MathExtensions
{
    /// <summary>
    /// Lookup table of digits used by base conversion, ordered as 0-9 followed by uppercase A-Z.
    /// </summary>
    private static readonly char[] charArray = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

    /// <summary>
    /// Maps a decimal precision (0 through 29) to the corresponding double tolerance of ten raised to the negative precision.
    /// </summary>
    private static readonly ReadOnlyDictionary<int, double> digitsMaps;

    /// <summary>
    /// Maps a decimal precision (0 through 29) to the corresponding decimal tolerance of ten raised to the negative precision.
    /// </summary>
    /// <remarks>The dictionary is populated once and is safe for concurrent reads.</remarks>
    private static readonly ReadOnlyDictionary<int, decimal> decimalDigitsMaps;

    /// <summary>
    /// Initializes the cached double and decimal tolerance maps used by the precision-aware comparison methods.
    /// </summary>
    /// <remarks>The runtime invokes this constructor automatically before any static member is accessed.</remarks>
    static MathExtensions()
    {
        digitsMaps = Enumerable.Range(0, 30).ToReadOnlyDictionary(i => i, i => 1 / Math.Pow(10, i));
        decimalDigitsMaps = Enumerable.Range(0, 30).ToReadOnlyDictionary(i => i, i => (decimal)(1 / Math.Pow(10, i)));
    }

    /// <summary>
    /// Determines whether a <see cref="double"/> is approximately zero within the specified decimal precision.
    /// </summary>
    /// <param name="doubleValue">The value to test.</param>
    /// <param name="digits">The number of decimal digits of tolerance; defaults to 6.</param>
    /// <returns><see langword="true"/> when <paramref name="doubleValue"/> lies between the negative and positive tolerance; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="digits"/> is zero or negative.</exception>
    /// <exception cref="NotSupportedException">Thrown when no tolerance is cached for <paramref name="digits"/>.</exception>
    /// <remarks>The tolerance is ten raised to the negative <paramref name="digits"/> power.</remarks>
    public static bool IsCoerceZore(this double doubleValue, int digits = 6)
    {
        _ = digits <= 0 ? throw new ArgumentOutOfRangeException(nameof(digits)) : 0;

        if (digitsMaps.TryGetValue(digits, out double offset) == false)
        {
            throw new NotSupportedException("invalid digits");
        }
        return -offset <= doubleValue && doubleValue <= offset;
    }

    /// <summary>
    /// Determines whether a <see cref="float"/> is approximately zero within the specified decimal precision.
    /// </summary>
    /// <param name="floatValue">The value to test.</param>
    /// <param name="digits">The number of decimal digits of tolerance; defaults to 6.</param>
    /// <returns><see langword="true"/> when <paramref name="floatValue"/> lies between the negative and positive tolerance; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="digits"/> is zero or negative.</exception>
    /// <exception cref="NotSupportedException">Thrown when no tolerance is cached for <paramref name="digits"/>.</exception>
    /// <remarks>The comparison uses the double-precision tolerance for <paramref name="digits"/>.</remarks>
    public static bool IsCoerceZore(this float floatValue, int digits = 6)
    {
        _ = digits <= 0 ? throw new ArgumentOutOfRangeException(nameof(digits)) : 0;

        if (digitsMaps.TryGetValue(digits, out double offset) == false)
        {
            throw new NotSupportedException("invalid digits");
        }

        return -offset <= floatValue && floatValue <= offset;
    }

    /// <summary>
    /// Determines whether a <see cref="decimal"/> is approximately zero within the specified decimal precision.
    /// </summary>
    /// <param name="decimalValue">The value to test.</param>
    /// <param name="digits">The number of decimal digits of tolerance; defaults to 6.</param>
    /// <returns><see langword="true"/> when <paramref name="decimalValue"/> lies between the negative and positive tolerance; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="digits"/> is zero or negative.</exception>
    /// <exception cref="NotSupportedException">Thrown when no tolerance is cached for <paramref name="digits"/>.</exception>
    /// <remarks>The comparison uses the cached decimal tolerance for <paramref name="digits"/>.</remarks>
    public static bool IsCoerceZore(this decimal decimalValue, int digits = 6)
    {
        _ = digits <= 0 ? throw new ArgumentOutOfRangeException(nameof(digits)) : 0;

        if (decimalDigitsMaps.TryGetValue(digits, out decimal offset) == false)
        {
            throw new NotSupportedException("invalid digits");
        }

        return -offset <= decimalValue && decimalValue <= offset;
    }

    /// <summary>
    /// Determines whether two <see cref="double"/> values are equal within the specified decimal precision.
    /// </summary>
    /// <param name="input">The value to test.</param>
    /// <param name="compare">The reference value.</param>
    /// <param name="digits">The number of decimal digits of tolerance; defaults to 6.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> lies within the tolerance around <paramref name="compare"/>; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="digits"/> is zero or negative.</exception>
    /// <exception cref="NotSupportedException">Thrown when no tolerance is cached for <paramref name="digits"/>.</exception>
    public static bool CoerceEquals(this double input, double compare, int digits = 6)
    {
        _ = digits <= 0 ? throw new ArgumentOutOfRangeException(nameof(digits)) : 0;

        if (digitsMaps.TryGetValue(digits, out double offset) == false)
        {
            throw new NotSupportedException("invalid digits");
        }

        return compare - offset <= input && input <= compare + offset;
    }

    /// <summary>
    /// Determines whether two <see cref="float"/> values are equal within the specified decimal precision.
    /// </summary>
    /// <param name="input">The value to test.</param>
    /// <param name="compare">The reference value.</param>
    /// <param name="digits">The number of decimal digits of tolerance; defaults to 6.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> lies within the tolerance around <paramref name="compare"/>; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="digits"/> is zero or negative.</exception>
    /// <exception cref="NotSupportedException">Thrown when no tolerance is cached for <paramref name="digits"/>.</exception>
    public static bool CoerceEquals(this float input, float compare, int digits = 6)
    {
        _ = digits <= 0 ? throw new ArgumentOutOfRangeException(nameof(digits)) : 0;

        if (digitsMaps.TryGetValue(digits, out double offset) == false)
        {
            throw new NotSupportedException("invalid digits");
        }

        return compare - offset <= input && input <= compare + offset;
    }

    /// <summary>
    /// Determines whether two <see cref="decimal"/> values are equal within the specified decimal precision.
    /// </summary>
    /// <param name="input">The value to test.</param>
    /// <param name="compare">The reference value.</param>
    /// <param name="digits">The number of decimal digits of tolerance; defaults to 6.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> lies within the tolerance around <paramref name="compare"/>; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="digits"/> is zero or negative.</exception>
    /// <exception cref="NotSupportedException">Thrown when no tolerance is cached for <paramref name="digits"/>.</exception>
    public static bool CoerceEquals(this decimal input, decimal compare, int digits = 6)
    {
        _ = digits <= 0 ? throw new ArgumentOutOfRangeException(nameof(digits)) : 0;

        if (decimalDigitsMaps.TryGetValue(digits, out decimal offset) == false)
        {
            throw new NotSupportedException("invalid digits");
        }

        return compare - offset <= input && input <= compare + offset;
    }

    /// <summary>
    /// Clamps a <see cref="byte"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static byte CoerceIn(this byte input, byte minValue, byte maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="short"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static short CoerceIn(this short input, short minValue, short maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps an <see cref="int"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static int CoerceIn(this int input, int minValue, int maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="long"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static long CoerceIn(this long input, long minValue, long maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="float"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static float CoerceIn(this float input, float minValue, float maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="double"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static double CoerceIn(this double input, double minValue, double maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="decimal"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static decimal CoerceIn(this decimal input, decimal minValue, decimal maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps an <see cref="sbyte"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static sbyte CoerceIn(this sbyte input, sbyte minValue, sbyte maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="ushort"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static ushort CoerceIn(this ushort input, ushort minValue, ushort maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="uint"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static uint CoerceIn(this uint input, uint minValue, uint maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Clamps a <see cref="ulong"/> to the range bounded by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <param name="input">The value to clamp.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> is at or below it.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> is at or above it.</param>
    /// <returns><paramref name="minValue"/> or <paramref name="maxValue"/> when <paramref name="input"/> is outside the bounds; otherwise <paramref name="input"/>.</returns>
    public static ulong CoerceIn(this ulong input, ulong minValue, ulong maxValue)
    {
        return input <= minValue ? minValue : (input >= maxValue ? maxValue : input);
    }

    /// <summary>
    /// Returns the larger of a <see cref="byte"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static byte CoerceAtLeast(this byte input, byte minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="short"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static short CoerceAtLeast(this short input, short minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of an <see cref="int"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static int CoerceAtLeast(this int input, int minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="long"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static long CoerceAtLeast(this long input, long minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="float"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static float CoerceAtLeast(this float input, float minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="double"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static double CoerceAtLeast(this double input, double minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="decimal"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static decimal CoerceAtLeast(this decimal input, decimal minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of an <see cref="sbyte"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static sbyte CoerceAtLeast(this sbyte input, sbyte minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="ushort"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static ushort CoerceAtLeast(this ushort input, ushort minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="uint"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static uint CoerceAtLeast(this uint input, uint minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the larger of a <see cref="ulong"/> and a minimum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="minValue"/>.</param>
    /// <param name="minValue">The lower bound returned when <paramref name="input"/> does not exceed it.</param>
    /// <returns><paramref name="minValue"/> when <paramref name="input"/> is less than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static ulong CoerceAtLeast(this ulong input, ulong minValue)
    {
        return input <= minValue ? minValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="byte"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static byte CoerceAtMost(this byte input, byte maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="short"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static short CoerceAtMost(this short input, short maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of an <see cref="int"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static int CoerceAtMost(this int input, int maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="long"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static long CoerceAtMost(this long input, long maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="float"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static float CoerceAtMost(this float input, float maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="double"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static double CoerceAtMost(this double input, double maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="decimal"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static decimal CoerceAtMost(this decimal input, decimal maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of an <see cref="sbyte"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static sbyte CoerceAtMost(this sbyte input, sbyte maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="ushort"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static ushort CoerceAtMost(this ushort input, ushort maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="uint"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static uint CoerceAtMost(this uint input, uint maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Returns the smaller of a <see cref="ulong"/> and a maximum bound.
    /// </summary>
    /// <param name="input">The value to compare with <paramref name="maxValue"/>.</param>
    /// <param name="maxValue">The upper bound returned when <paramref name="input"/> reaches or exceeds it.</param>
    /// <returns><paramref name="maxValue"/> when <paramref name="input"/> is greater than or equal to it; otherwise <paramref name="input"/>.</returns>
    public static ulong CoerceAtMost(this ulong input, ulong maxValue)
    {
        return input >= maxValue ? maxValue : input;
    }

    /// <summary>
    /// Selects one of two <see cref="byte"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static byte CoerceWhen(this byte trueValue, bool condition, byte falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="short"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static short CoerceWhen(this short trueValue, bool condition, short falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="int"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static int CoerceWhen(this int trueValue, bool condition, int falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="long"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static long CoerceWhen(this long trueValue, bool condition, long falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="float"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static float CoerceWhen(this float trueValue, bool condition, float falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="double"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static double CoerceWhen(this double trueValue, bool condition, double falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="decimal"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static decimal CoerceWhen(this decimal trueValue, bool condition, decimal falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="sbyte"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static sbyte CoerceWhen(this sbyte trueValue, bool condition, sbyte falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="ushort"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static ushort CoerceWhen(this ushort trueValue, bool condition, ushort falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="uint"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static uint CoerceWhen(this uint trueValue, bool condition, uint falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Selects one of two <see cref="ulong"/> values based on a Boolean condition.
    /// </summary>
    /// <param name="trueValue">The value returned when <paramref name="condition"/> is <see langword="true"/>.</param>
    /// <param name="condition">The condition that determines which value is returned.</param>
    /// <param name="falseValue">The value returned when <paramref name="condition"/> is <see langword="false"/>.</param>
    /// <returns><paramref name="trueValue"/> when <paramref name="condition"/> is <see langword="true"/>; otherwise <paramref name="falseValue"/>.</returns>
    public static ulong CoerceWhen(this ulong trueValue, bool condition, ulong falseValue)
    {
        return condition ? trueValue : falseValue;
    }

    /// <summary>
    /// Determines whether a <see cref="double"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this double input, double minValue, double maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether a <see cref="float"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this float input, float minValue, float maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether a <see cref="decimal"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this decimal input, decimal minValue, decimal maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether an <see cref="int"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this int input, int minValue, int maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether a <see cref="short"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this short input, short minValue, short maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether a <see cref="byte"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this byte input, byte minValue, byte maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether an <see cref="sbyte"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this sbyte input, sbyte minValue, sbyte maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether a <see cref="ushort"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this ushort input, ushort minValue, ushort maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether a <see cref="uint"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this uint input, uint minValue, uint maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Determines whether a <see cref="ulong"/> lies within the range defined by <paramref name="minValue"/> and <paramref name="maxValue"/>.
    /// </summary>
    /// <remarks>If <paramref name="minValue"/> is greater than <paramref name="maxValue"/>, the range is empty and the method returns <see langword="false"/>.</remarks>
    /// <param name="input">The value to test.</param>
    /// <param name="minValue">The lower bound of the range.</param>
    /// <param name="maxValue">The upper bound of the range.</param>
    /// <param name="includeEquals"><see langword="true"/> to make both bounds inclusive; <see langword="false"/> to make both bounds exclusive.</param>
    /// <returns><see langword="true"/> when <paramref name="input"/> satisfies the selected range check; otherwise <see langword="false"/>.</returns>
    public static bool VerifyIn(this ulong input, ulong minValue, ulong maxValue, bool includeEquals = true)
    {
        return includeEquals
            ? (minValue <= input && input <= maxValue)
            : (minValue < input && input < maxValue);
    }

    /// <summary>
    /// Returns the absolute value of a <see cref="short"/>.
    /// </summary>
    /// <param name="value">The value whose absolute value is computed.</param>
    /// <returns>The non-negative absolute value of <paramref name="value"/>.</returns>
    /// <exception cref="OverflowException">Thrown when <paramref name="value"/> equals <see cref="short.MinValue"/>.</exception>
    public static short Abs(this short value)
    {
        return Math.Abs(value);
    }

    /// <summary>
    /// Returns the absolute value of an <see cref="sbyte"/>.
    /// </summary>
    /// <param name="value">The value whose absolute value is computed.</param>
    /// <returns>The non-negative absolute value of <paramref name="value"/>.</returns>
    /// <exception cref="OverflowException">Thrown when <paramref name="value"/> equals <see cref="sbyte.MinValue"/>.</exception>
    public static sbyte Abs(this sbyte value)
    {
        return Math.Abs(value);
    }

    /// <summary>
    /// Returns the absolute value of an <see cref="int"/>.
    /// </summary>
    /// <param name="value">The value whose absolute value is computed.</param>
    /// <returns>The non-negative absolute value of <paramref name="value"/>.</returns>
    /// <exception cref="OverflowException">Thrown when <paramref name="value"/> equals <see cref="int.MinValue"/>.</exception>
    public static int Abs(this int value)
    {
        return Math.Abs(value);
    }

    /// <summary>
    /// Returns the absolute value of a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The value whose absolute value is computed.</param>
    /// <returns>The non-negative absolute value of <paramref name="value"/>.</returns>
    /// <exception cref="OverflowException">Thrown when <paramref name="value"/> equals <see cref="long.MinValue"/>.</exception>
    public static long Abs(this long value)
    {
        return Math.Abs(value);
    }

    /// <summary>
    /// Returns the absolute value of a <see cref="float"/>.
    /// </summary>
    /// <param name="value">The value whose absolute value is computed.</param>
    /// <returns>The non-negative absolute value of <paramref name="value"/>; <see cref="float.NaN"/> and positive infinity are returned unchanged.</returns>
    public static float Abs(this float value)
    {
        return Math.Abs(value);
    }

    /// <summary>
    /// Returns the absolute value of a <see cref="double"/>.
    /// </summary>
    /// <param name="value">The value whose absolute value is computed.</param>
    /// <returns>The non-negative absolute value of <paramref name="value"/>; <see cref="double.NaN"/> and positive infinity are returned unchanged.</returns>
    public static double Abs(this double value)
    {
        return Math.Abs(value);
    }

    /// <summary>
    /// Returns the absolute value of a <see cref="decimal"/>.
    /// </summary>
    /// <param name="value">The value whose absolute value is computed.</param>
    /// <returns>The non-negative absolute value of <paramref name="value"/>.</returns>
    /// <exception cref="OverflowException">Thrown when <paramref name="value"/> equals <see cref="decimal.MinValue"/>.</exception>
    public static decimal Abs(this decimal value)
    {
        return Math.Abs(value);
    }

    /// <summary>
    /// Rounds a <see cref="decimal"/> to a specified number of fractional digits using the given midpoint strategy.
    /// </summary>
    /// <param name="value">The value to round.</param>
    /// <param name="decimals">The number of fractional digits to keep; defaults to 2.</param>
    /// <param name="mode">The strategy used when <paramref name="value"/> is exactly halfway between two rounded values; defaults to <see cref="MidpointRounding.AwayFromZero"/>.</param>
    /// <returns>The rounded value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="decimals"/> is outside the range supported by <see cref="decimal"/>.</exception>
    public static decimal Round(this decimal value, int decimals = 2, MidpointRounding mode = MidpointRounding.AwayFromZero)
    {
        return Math.Round(value, decimals, mode);
    }

    /// <summary>
    /// Rounds a <see cref="double"/> to a specified number of fractional digits using the given midpoint strategy.
    /// </summary>
    /// <param name="value">The value to round.</param>
    /// <param name="decimals">The number of fractional digits to keep; defaults to 2.</param>
    /// <param name="mode">The strategy used when <paramref name="value"/> is exactly halfway between two rounded values; defaults to <see cref="MidpointRounding.AwayFromZero"/>.</param>
    /// <returns>The rounded value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="decimals"/> is outside the range supported by <see cref="double"/>.</exception>
    public static double Round(this double value, int decimals = 2, MidpointRounding mode = MidpointRounding.AwayFromZero)
    {
        return Math.Round(value, decimals, mode);
    }

    /// <summary>
    /// Rounds a <see cref="float"/> to a specified number of fractional digits using the given midpoint strategy.
    /// </summary>
    /// <param name="value">The value to round.</param>
    /// <param name="decimals">The number of fractional digits to keep; defaults to 2.</param>
    /// <param name="mode">The strategy used when <paramref name="value"/> is exactly halfway between two rounded values; defaults to <see cref="MidpointRounding.AwayFromZero"/>.</param>
    /// <returns>The rounded value, computed in <see cref="double"/> precision and cast back to <see cref="float"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="decimals"/> is outside the range supported by <see cref="double"/>.</exception>
    public static float Round(this float value, int decimals = 2, MidpointRounding mode = MidpointRounding.AwayFromZero)
    {
        return (float)Math.Round((double)value, decimals, mode);
    }

    /// <summary>
    /// Converts a positive decimal number to its string representation in the specified base.
    /// </summary>
    /// <remarks>Digits with values 10 through 35 are represented by uppercase letters A through Z. A value of zero or
    /// a negative value produces an empty string because the internal conversion loop only processes positive quotients.</remarks>
    /// <param name="decimalNumber">The decimal number to convert.</param>
    /// <param name="targetBase">The target base, which must be between 2 and 36 inclusive.</param>
    /// <returns>The converted representation in <paramref name="targetBase"/>, or an empty string when <paramref name="decimalNumber"/> is zero or negative.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="targetBase"/> is less than 2 or greater than 36.</exception>
    public static string BaseConversion(long decimalNumber, byte targetBase)
    {
        _ = targetBase is < 2 or > 36 ? throw new ArgumentException("target base must be 2 ~ 36") : 0;

        char[] chars = Pick(decimalNumber, targetBase).Reverse().ToArray();

        return new string(chars);

        static IEnumerable<char> Pick(long decimalNumber, byte targetBase)
        {
            long quotient = decimalNumber;

            while (quotient > 0)
            {
                long remainder = quotient % targetBase;

                quotient /= targetBase;

                yield return charArray[remainder];
            }
        }
    }

    #region number


    /// <summary>
    /// Attempts to interpret an object as a numeric value and returns it as a <see cref="double"/>.
    /// </summary>
    /// <remarks>All integral primitive types, <see cref="float"/>, <see cref="double"/>, and <see cref="decimal"/> are accepted.
    /// A <see cref="ulong"/> value is converted to <see cref="double"/>, which may lose precision for large values.</remarks>
    /// <param name="obj">The object to inspect; <see langword="null"/> is not numeric.</param>
    /// <param name="doubleValue">Receives the numeric value converted to <see cref="double"/> when the method returns <see langword="true"/>; otherwise receives 0.</param>
    /// <returns><see langword="true"/> when <paramref name="obj"/> is a supported numeric type; otherwise <see langword="false"/>.</returns>
    public static bool IsNumber(this object? obj, out double doubleValue)
    {
        doubleValue = 0d;

        if (obj is null)
        {
            return false;
        }

        if (obj is sbyte @sbyte)
        {
            doubleValue = @sbyte;
            return true;
        }

        if (obj is byte @byte)
        {
            doubleValue = @byte;
            return true;
        }

        if (obj is short @short)
        {
            doubleValue = @short;
            return true;
        }
        if (obj is ushort @ushort)
        {
            doubleValue = @ushort;
            return true;
        }
        if (obj is int @int)
        {
            doubleValue = @int;
            return true;
        }
        if (obj is uint @uint)
        {
            doubleValue = @uint;
            return true;
        }
        if (obj is long @long)
        {
            doubleValue = @long;
            return true;
        }
        if (obj is ulong @ulong)
        {
            doubleValue = @ulong;
            return true;
        }
        if (obj is float @false)
        {
            doubleValue = @false;
            return true;
        }
        if (obj is double @double)
        {
            doubleValue = @double;
            return true;
        }
        if (obj is decimal @decimal)
        {
            doubleValue = (double)@decimal;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines whether a value is one of the supported numeric primitive types or <see cref="decimal"/>.
    /// </summary>
    /// <param name="target">The value to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="target"/> is a supported numeric value; otherwise <see langword="false"/>.</returns>
    public static bool IsNumber(this object target)
    {
        return target is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;
    }

    /// <summary>
    /// Cached <see cref="Type"/> instances for the numeric primitive types recognized by <see cref="IsNumberType(Type)"/>.
    /// </summary>
    private static readonly Type sbyteType = typeof(sbyte),
        byteType = typeof(byte),
        shortType = typeof(short),
        ushortType = typeof(ushort),
        intType = typeof(int),
        uintType = typeof(uint),
        longType = typeof(long),
        ulongType = typeof(ulong),
        floatType = typeof(float),
        doubleType = typeof(double),
        decimalType = typeof(decimal);

    /// <summary>
    /// Determines whether a <see cref="Type"/> is one of the supported numeric primitive types or <see cref="decimal"/>.
    /// </summary>
    /// <param name="target">The type to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="target"/> is one of the supported numeric types; otherwise <see langword="false"/>.</returns>
    public static bool IsNumberType(this Type target)
    {
        return target == sbyteType || target == byteType || target == shortType || target == ushortType || target == intType || target == uintType || target == longType || target == ulongType || target == floatType || target == doubleType || target == decimalType;
    }

    /// <summary>
    /// Determines whether a value implements one of the supported generic numeric collection interfaces.
    /// </summary>
    /// <remarks>The check matches <see cref="ICollection{T}"/> closed over any supported numeric primitive type or <see cref="decimal"/>.</remarks>
    /// <typeparam name="T">The static type of <paramref name="target"/>.</typeparam>
    /// <param name="target">The value to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="target"/> implements a supported numeric collection interface; otherwise <see langword="false"/>.</returns>
    public static bool IsNumberCollection<T>(this T target)
    {
        return target is ICollection<sbyte> or ICollection<byte> or ICollection<short> or ICollection<ushort> or ICollection<int> or ICollection<uint> or ICollection<long> or ICollection<ulong> or ICollection<float> or ICollection<double> or ICollection<decimal>;
    }

    /// <summary>
    /// Cached closed <see cref="ICollection{T}"/> type instances for the numeric collection types recognized by <see cref="IsNumberCollectionType(Type)"/>.
    /// </summary>
    private static readonly Type sbyteCollectionType = typeof(ICollection<sbyte>),
        byteCollectionType = typeof(ICollection<byte>),
        shortCollectionType = typeof(ICollection<short>),
        ushortCollectionType = typeof(ICollection<ushort>),
        intCollectionType = typeof(ICollection<int>),
        uintCollectionType = typeof(ICollection<uint>),
        longCollectionType = typeof(ICollection<long>),
        ulongCollectionType = typeof(ICollection<ulong>),
        floatCollectionType = typeof(ICollection<float>),
        doubleCollectionType = typeof(ICollection<double>),
        decimalCollectionType = typeof(ICollection<decimal>);

    /// <summary>
    /// Determines whether a <see cref="Type"/> is exactly one of the supported closed numeric <see cref="ICollection{T}"/> types.
    /// </summary>
    /// <param name="target">The type to inspect.</param>
    /// <returns><see langword="true"/> when <paramref name="target"/> equals a supported numeric collection type; otherwise <see langword="false"/>.</returns>
    public static bool IsNumberCollectionType(this Type target)
    {
        return target == sbyteCollectionType
            || target == byteCollectionType
            || target == shortCollectionType
            || target == ushortCollectionType
            || target == intCollectionType
            || target == uintCollectionType
            || target == longCollectionType
            || target == ulongCollectionType
            || target == floatCollectionType
            || target == doubleCollectionType
            || target == decimalCollectionType;
    }

    #endregion
}
