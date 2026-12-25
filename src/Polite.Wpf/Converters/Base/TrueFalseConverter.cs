namespace Polite.Wpf;

/// <summary>
/// Abstract class for converting between true/false values and a specified type. It provides properties for defining
/// true and false representations.
/// </summary>
/// <typeparam name="T">Specifies the type that will be converted to and from true/false values.</typeparam>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class TrueFalseConverter<T> : ValueConverterBase<T, object>, IValueConverter
{
    /// <summary>
    /// Represents a property that can hold a value indicating true. The value can be null.
    /// </summary>
    public object? True { get; set; }

    /// <summary>
    /// Represents a property that can hold a nullable object value. It is typically used to indicate a false state or
    /// condition.
    /// </summary>
    public object? False { get; set; }
}
