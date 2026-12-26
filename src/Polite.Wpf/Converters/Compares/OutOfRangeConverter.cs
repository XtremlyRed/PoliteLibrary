namespace Polite.Wpf;

/// <summary>
/// Converts a numeric value to a boolean based on whether it falls within a specified range. It includes options for
/// minimum and maximum values.
/// </summary>
public class OutOfRangeConverter : RangeConverter
{
    internal override bool InRangeCompare(IComparable comparableValue)
    {
        return !base.InRangeCompare(comparableValue);
    }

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
