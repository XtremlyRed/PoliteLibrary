namespace Polite.Wpf;

/// <summary>
/// Converts a comparable binding value into a true/false result by checking whether it is less than the configured
/// <see cref="CompareConverter.Compare"/> value.
/// </summary>
/// <remarks>
/// <para>
/// This converter uses <see cref="CompareMode.LessThan"/>, which evaluates <c>value.CompareTo(Compare) &lt; 0</c>.
/// It returns <see cref="TrueFalseConverter{T}.True"/> when the binding value is less than the reference value and
/// <see cref="TrueFalseConverter{T}.False"/> otherwise.
/// </para>
/// <para>
/// The converter can be used directly as a markup extension in XAML bindings.
/// </para>
/// </remarks>
public class LessThanConverter : CompareConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LessThanConverter"/> class configured for less-than comparison.
    /// </summary>
    public LessThanConverter()
        : base(CompareMode.LessThan) { }
}
