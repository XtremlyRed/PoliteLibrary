namespace Polite.Wpf;

/// <summary>
/// Provides the shared base implementation for converters that translate a condition into one of two configurable
/// result objects.
/// </summary>
/// <typeparam name="T">
/// The type of the incoming binding value that derived converters evaluate before selecting the true or false result.
/// </typeparam>
/// <remarks>
/// <para>
/// This class is designed as an implementation detail for the boolean, comparison, range, and object-state converters
/// in the library. It is not intended to be used directly from application code.
/// </para>
/// <para>
/// Derived converters override the conversion logic and return <see cref="True"/> when the condition is satisfied and
/// <see cref="False"/> when it is not. Both results are stored as <see cref="object"/> values, which allows a binding
/// to return arbitrary values such as <see cref="bool"/>, <see cref="string"/>, <see cref="System.Windows.Visibility"/>,
/// or any other object supported by the binding target.
/// </para>
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class TrueFalseConverter<T> : ValueConverterBase<T, object>, IValueConverter
{
    /// <summary>
    /// Gets or sets the object that is returned when the evaluated condition is <see langword="true"/>.
    /// </summary>
    /// <value>
    /// The result supplied by the caller for the true branch. The default value is <see langword="null"/>.
    /// </value>
    public object? True { get; set; }

    /// <summary>
    /// Gets or sets the object that is returned when the evaluated condition is <see langword="false"/>.
    /// </summary>
    /// <value>
    /// The result supplied by the caller for the false branch. The default value is <see langword="null"/>.
    /// </value>
    public object? False { get; set; }
}
