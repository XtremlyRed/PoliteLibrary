namespace Polite.Wpf;

/// <summary>
/// Converts a comparable binding value into a true/false result by checking whether it is less than or equal to the
/// configured <see cref="CompareConverter.Compare"/> value.
/// </summary>
/// <remarks>
/// <para>
/// This converter uses <see cref="CompareMode.LessThanOrEqual"/>, which evaluates
/// <c>value.CompareTo(Compare) &lt;= 0</c>. It returns <see cref="TrueFalseConverter{T}.True"/> when the binding value
/// is less than or equal to the reference value and <see cref="TrueFalseConverter{T}.False"/> otherwise.
/// </para>
/// <para>
/// The converter can be used directly as a markup extension in XAML bindings.
/// </para>
/// </remarks>
public class LessThanOrEqualConverter : CompareConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LessThanOrEqualConverter"/> class configured for
    /// less-than-or-equal comparison.
    /// </summary>
    public LessThanOrEqualConverter()
        : base(CompareMode.LessThanOrEqual) { }
}
