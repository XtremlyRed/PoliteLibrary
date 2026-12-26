using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Converts a comparable binding value into a true/false result by checking whether it lies within the inclusive or
/// exclusive range defined by <see cref="MinValue"/> and <see cref="MaxValue"/>.
/// </summary>
/// <remarks>
/// <para>
/// Both bounds are required before conversion. The converter first attempts a numeric comparison that supports mixed
/// numeric types and uses <see cref="decimal"/> arithmetic when all operands are integral or decimal, avoiding precision
/// loss for large integer values. If any operand is a floating-point value, the comparison is performed using
/// <see cref="double"/>.
/// </para>
/// <para>
/// When the value or bounds are not numeric, the converter falls back to <see cref="IComparable.CompareTo"/> through
/// <see cref="InRangeCompare"/>. The bounds are expected to be comparable with the binding value.
/// </para>
/// <para>
/// When <see cref="IncludeEquals"/> is <see langword="false"/> (the default), the lower and upper bounds are excluded.
/// When it is <see langword="true"/>, values equal to either bound are considered inside the range. An inverted range
/// where <see cref="MinValue"/> is greater than <see cref="MaxValue"/> produces no inside values. NaN values and NaN
/// bounds are treated as outside the range.
/// </para>
/// </remarks>
public class RangeConverter : TrueFalseConverter<object>
{
    /// <summary>
    /// Gets or sets the lower bound of the range.
    /// </summary>
    /// <value>
    /// An <see cref="IComparable"/> value representing the minimum accepted value. The property must be set before the
    /// converter is used; otherwise, conversion throws an <see cref="InvalidOperationException"/>.
    /// </value>
    public IComparable MinValue { get; set; } = default!;

    /// <summary>
    /// Gets or sets the upper bound of the range.
    /// </summary>
    /// <value>
    /// An <see cref="IComparable"/> value representing the maximum accepted value. The property must be set before the
    /// converter is used; otherwise, conversion throws an <see cref="InvalidOperationException"/>.
    /// </value>
    public IComparable MaxValue { get; set; } = default!;

    /// <summary>
    /// Gets or sets a value indicating whether values equal to <see cref="MinValue"/> or <see cref="MaxValue"/> are
    /// considered inside the range.
    /// </summary>
    /// <value>
    /// <see langword="true"/> to include both bounds; <see langword="false"/> to exclude both bounds. The default is
    /// <see langword="false"/>.
    /// </value>
    public bool IncludeEquals { get; set; }

    /// <summary>
    /// Evaluates whether the binding value lies within the configured range and returns the configured true or false
    /// result object.
    /// </summary>
    /// <param name="value">The value to test against <see cref="MinValue"/> and <see cref="MaxValue"/>.</param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the converter returns the configured result
    /// objects unchanged.
    /// </param>
    /// <param name="parameter">An optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used by the range comparison.
    /// </param>
    /// <returns>
    /// <see cref="TrueFalseConverter{T}.True"/> when the value is inside the range; otherwise,
    /// <see cref="TrueFalseConverter{T}.False"/>.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="MinValue"/> or <see cref="MaxValue"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is <see langword="null"/> or does not implement
    /// <see cref="IComparable"/>.
    /// </exception>
    protected override object? Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (MinValue is null || MaxValue is null)
        {
            throw new InvalidOperationException("MinValue and MaxValue must be set before conversion.");
        }

        if (value is not IComparable comparableValue)
        {
            throw new ArgumentException("value must be IComparable");
        }

        if (TryInRangeCompareNumber(comparableValue, out bool inRange, out bool isNaN))
        {
            return inRange ? True : False;
        }

        inRange = InRangeCompare(comparableValue);

        return inRange ? True : False;
    }

    /// <summary>
    /// Performs the fallback range check for non-numeric comparable values using <see cref="IComparable.CompareTo"/>.
    /// </summary>
    /// <param name="comparableValue">The value to compare with <see cref="MinValue"/> and <see cref="MaxValue"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the value is inside the configured range; otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// When <see cref="IncludeEquals"/> is <see langword="true"/>, a value equal to either bound is considered inside.
    /// When it is <see langword="false"/>, both bounds are excluded. The bounds and the value must be mutually
    /// comparable; otherwise, <see cref="IComparable.CompareTo"/> can throw an <see cref="ArgumentException"/>.
    /// </remarks>
    internal virtual bool InRangeCompare(IComparable comparableValue)
    {
        if (IncludeEquals && comparableValue.CompareTo(MinValue) >= 0 && MaxValue.CompareTo(comparableValue) >= 0)
        {
            return true;
        }
        else if (comparableValue.CompareTo(MinValue) > 0 && MaxValue.CompareTo(comparableValue) > 0)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Attempts to perform the range check using numeric semantics that support mixed numeric types and explicit NaN
    /// handling.
    /// </summary>
    /// <param name="comparableValue">The value to test against the configured bounds.</param>
    /// <param name="inRange">
    /// When this method returns <see langword="true"/>, receives <see langword="true"/> when the value is inside the
    /// range; otherwise, <see langword="false"/>. NaN operands produce <see langword="false"/>.
    /// </param>
    /// <param name="isNaN">
    /// When this method returns <see langword="true"/>, indicates whether the value or either bound is NaN.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the numeric comparison was performed; <see langword="false"/> when any operand is
    /// not a supported numeric type and the caller should use <see cref="InRangeCompare"/> instead.
    /// </returns>
    /// <remarks>
    /// Integral and <see cref="decimal"/> operands are compared using <see cref="decimal"/> arithmetic. If any operand
    /// is <see cref="float"/> or <see cref="double"/>, all operands are converted to <see cref="double"/> and compared
    /// using floating-point arithmetic. NaN in the value or either bound results in
    /// <paramref name="isNaN"/> being <see langword="true"/> and <paramref name="inRange"/> being
    /// <see langword="false"/>.
    /// </remarks>
    internal virtual bool TryInRangeCompareNumber(IComparable comparableValue, out bool inRange, out bool isNaN)
    {
        inRange = false;
        isNaN = false;

        if (!IsNumericType(comparableValue) || !IsNumericType(MinValue) || !IsNumericType(MaxValue))
        {
            return false;
        }

        if (IsNaN(comparableValue) || IsNaN(MinValue) || IsNaN(MaxValue))
        {
            isNaN = true;
            return true;
        }

        if (TryGetDecimal(comparableValue, out decimal currentDecimal) && TryGetDecimal(MinValue, out decimal minDecimal) && TryGetDecimal(MaxValue, out decimal maxDecimal))
        {
            inRange = IncludeEquals ? currentDecimal >= minDecimal && currentDecimal <= maxDecimal : currentDecimal > minDecimal && currentDecimal < maxDecimal;
            return true;
        }

        double current = System.Convert.ToDouble(comparableValue);
        double minValue = System.Convert.ToDouble(MinValue);
        double maxValue = System.Convert.ToDouble(MaxValue);

        inRange = IncludeEquals ? current >= minValue && current <= maxValue : current > minValue && current < maxValue;
        return true;
    }

    /// <summary>
    /// Determines whether the specified value is one of the numeric types supported by the optimized range comparison.
    /// </summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>
    /// <see langword="true"/> for integral types, <see cref="float"/>, <see cref="double"/>, and
    /// <see cref="decimal"/>; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool IsNumericType(IComparable value)
    {
        return value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
    }

    /// <summary>
    /// Determines whether the specified value is a floating-point NaN value.
    /// </summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="value"/> is <see cref="float.NaN"/> or
    /// <see cref="double.NaN"/>; otherwise, <see langword="false"/>.
    /// </returns>
    private static bool IsNaN(IComparable value)
    {
        return (value is float floatValue && float.IsNaN(floatValue)) || (value is double doubleValue && double.IsNaN(doubleValue));
    }

    /// <summary>
    /// Attempts to convert a supported numeric value to <see cref="decimal"/> for exact comparison of integral and
    /// decimal operands.
    /// </summary>
    /// <param name="value">The numeric value to convert.</param>
    /// <param name="decimalValue">
    /// When this method returns <see langword="true"/>, receives the decimal representation of
    /// <paramref name="value"/>; otherwise, receives <c>0</c>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="value"/> is a <see cref="decimal"/> or an integral numeric type;
    /// <see langword="false"/> for floating-point values and unsupported types.
    /// </returns>
    private static bool TryGetDecimal(IComparable value, out decimal decimalValue)
    {
        switch (value)
        {
            case decimal dv:
                decimalValue = dv;
                return true;
            case byte b:
                decimalValue = b;
                return true;
            case sbyte sb:
                decimalValue = sb;
                return true;
            case short s:
                decimalValue = s;
                return true;
            case ushort us:
                decimalValue = us;
                return true;
            case int i:
                decimalValue = i;
                return true;
            case uint ui:
                decimalValue = ui;
                return true;
            case long l:
                decimalValue = l;
                return true;
            case ulong ul:
                decimalValue = ul;
                return true;
            default:
                decimalValue = 0;
                return false;
        }
    }
}
