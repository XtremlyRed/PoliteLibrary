namespace Polite.Wpf;

/// <summary>
/// Converts a comparable binding value into a true/false result by checking whether it differs from the configured
/// <see cref="CompareConverter.Compare"/> value.
/// </summary>
/// <remarks>
/// <para>
/// This converter uses <see cref="CompareMode.NotEqual"/>, which evaluates <c>value.CompareTo(Compare) != 0</c>.
/// It returns <see cref="TrueFalseConverter{T}.True"/> when the values are different and
/// <see cref="TrueFalseConverter{T}.False"/> when they are equal.
/// </para>
/// <para>
/// The converter can be used directly as a markup extension in XAML bindings.
/// </para>
/// </remarks>
public class NotEqualConverter : CompareConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotEqualConverter"/> class configured for inequality comparison.
    /// </summary>
    public NotEqualConverter()
        : base(CompareMode.NotEqual) { }
}
