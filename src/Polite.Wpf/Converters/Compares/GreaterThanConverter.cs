namespace Polite.Wpf;

/// <summary>
/// Converts a comparable binding value into a true/false result by checking whether it is greater than the configured
/// <see cref="CompareConverter.Compare"/> value.
/// </summary>
/// <remarks>
/// <para>
/// This converter uses <see cref="CompareMode.GreaterThan"/>, which evaluates <c>value.CompareTo(Compare) &gt; 0</c>.
/// It returns <see cref="TrueFalseConverter{T}.True"/> when the binding value is greater than the reference value and
/// <see cref="TrueFalseConverter{T}.False"/> otherwise.
/// </para>
/// <para>
/// The converter can be used directly as a markup extension in XAML bindings.
/// </para>
/// </remarks>
public class GreaterThanConverter : CompareConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GreaterThanConverter"/> class configured for greater-than
    /// comparison.
    /// </summary>
    public GreaterThanConverter()
        : base(CompareMode.GreaterThan) { }
}
