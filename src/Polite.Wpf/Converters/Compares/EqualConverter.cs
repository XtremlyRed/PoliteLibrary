namespace Polite.Wpf;

/// <summary>
/// Converts a comparable binding value into a true/false result by checking whether it is equal to the configured
/// <see cref="CompareConverter.Compare"/> value.
/// </summary>
/// <remarks>
/// <para>
/// This converter uses <see cref="CompareMode.Equal"/>, which evaluates <c>value.CompareTo(Compare) == 0</c>.
/// It returns <see cref="TrueFalseConverter{T}.True"/> when the values are equal and
/// <see cref="TrueFalseConverter{T}.False"/> otherwise.
/// </para>
/// <para>
/// The converter can be used directly as a markup extension in XAML bindings.
/// </para>
/// </remarks>
public class EqualConverter : CompareConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EqualConverter"/> class configured for equality comparison.
    /// </summary>
    public EqualConverter()
        : base(CompareMode.Equal) { }
}
