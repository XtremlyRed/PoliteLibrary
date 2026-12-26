namespace Polite.Wpf;

/// <summary>
/// Converts a comparable binding value into a true/false result by checking whether it is outside the range defined by
/// <see cref="RangeConverter.MinValue"/> and <see cref="RangeConverter.MaxValue"/>.
/// </summary>
/// <remarks>
/// <para>
/// This converter is the logical complement of <see cref="RangeConverter"/> for normal values: it returns
/// <see cref="TrueFalseConverter{T}.True"/> when the value is outside the configured bounds and
/// <see cref="TrueFalseConverter{T}.False"/> when it is inside them.
/// </para>
/// <para>
/// Equality with the bounds is controlled by <see cref="RangeConverter.IncludeEquals"/> in the same way as in
/// <see cref="RangeConverter"/>. When <see cref="RangeConverter.IncludeEquals"/> is <see langword="true"/>, the
/// bounds are treated as inside the range, so this converter treats them as not out of range.
/// </para>
/// <para>
/// <see cref="double.NaN"/> and <see cref="float.NaN"/> are treated as neither inside nor outside a range, so this
/// converter returns <see cref="TrueFalseConverter{T}.False"/> for NaN values and NaN bounds.
/// </para>
/// </remarks>
public class OutOfRangeConverter : RangeConverter
{
    /// <summary>
    /// Evaluates whether a non-numeric comparable value is outside the configured range by negating the result of the
    /// base range check.
    /// </summary>
    /// <param name="comparableValue">The comparable value to evaluate against the range bounds.</param>
    /// <returns>
    /// <see langword="true"/> when the base range check reports that the value is outside the range; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    internal override bool InRangeCompare(IComparable comparableValue)
    {
        return !base.InRangeCompare(comparableValue);
    }

    /// <summary>
    /// Evaluates whether a numeric value is outside the configured range and handles NaN values consistently with
    /// <see cref="RangeConverter"/>.
    /// </summary>
    /// <param name="comparableValue">The numeric value to evaluate against the range bounds.</param>
    /// <param name="inRange">
    /// When this method returns <see langword="true"/>, receives <see langword="true"/> when the value is outside the
    /// range and <see langword="false"/> when it is inside the range or is NaN.
    /// </param>
    /// <param name="isNaN">
    /// When this method returns <see langword="true"/>, indicates whether the value or either bound is NaN.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the input was handled by the numeric comparison; <see langword="false"/> when the
    /// value or bounds are not numeric and the base converter should fall back to <see cref="InRangeCompare"/>.
    /// </returns>
    internal override bool TryInRangeCompareNumber(IComparable comparableValue, out bool inRange, out bool isNaN)
    {
        bool handled = base.TryInRangeCompareNumber(comparableValue, out inRange, out isNaN);

        if (!handled)
        {
            return false;
        }

        if (isNaN)
        {
            inRange = false;
            return true;
        }

        inRange = !inRange;
        return true;
    }
}
