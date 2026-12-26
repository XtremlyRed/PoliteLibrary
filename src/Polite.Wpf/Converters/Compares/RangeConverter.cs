using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// InRangeConverter checks if a numeric value is within a specified range defined by MinValue and MaxValue. It can
/// include equality in comparisons.
/// </summary>
public class RangeConverter : TrueFalseConverter<object>
{
    /// <summary>
    /// Represents the minimum value for a certain range or calculation. It can be both retrieved and modified.
    /// </summary>
    public IComparable MinValue { get; set; } = default!;

    /// <summary>
    /// Represents the maximum value that can be assigned. It is a double type property with both get and set accessors.
    /// </summary>
    public IComparable MaxValue { get; set; } = default!;

    /// <summary>
    /// Indicates whether equality comparisons should be included.
    /// </summary>
    public bool IncludeEquals { get; set; }

    /// <summary>
    /// Converts a numeric value to a boolean indicating if it falls within specified minimum and maximum bounds.
    /// </summary>
    /// <param name="value">The numeric value to be evaluated against the defined range.</param>
    /// <param name="targetType">Specifies the type to which the value is being converted.</param>
    /// <param name="parameter">An optional parameter that can be used for additional conversion settings.</param>
    /// <param name="culture">Defines the culture-specific formatting for the conversion process.</param>
    /// <returns>Returns true if the value is within the specified range; otherwise, returns false.</returns>
    /// <exception cref="ArgumentException">Thrown when the provided value is not a valid numeric type.</exception>
    protected override object? Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (MinValue is null || MaxValue is null)
        {
            throw new InvalidOperationException("MinValue and MaxValue must be set before conversion.");
        }

        if (value is not IComparable comparableValue)
        {
            throw new ArgumentException("value must be IComparable"); // throw
        }

        if (TryInRangeCompareNumber(comparableValue, out bool inRange, out bool isNaN))
        {
            return inRange ? True : False; // return True if the value is within the range, otherwise return False
        }

        inRange = InRangeCompare(comparableValue);

        return inRange ? True : False; // return True if the value is within the range, otherwise return False
    }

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

    private static bool IsNumericType(IComparable value)
    {
        return value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
    }

    private static bool IsNaN(IComparable value)
    {
        return (value is float floatValue && float.IsNaN(floatValue)) || (value is double doubleValue && double.IsNaN(doubleValue));
    }

    private static bool TryGetDecimal(IComparable value, out decimal decimalValue)
    {
        if (value is decimal dv)
        {
            decimalValue = dv;
            return true;
        }

        if (value is byte or sbyte or short or ushort or int or uint or long or ulong)
        {
            decimalValue = System.Convert.ToDecimal((long)value);
            return true;
        }

        decimalValue = 0;
        return false;
    }
}
