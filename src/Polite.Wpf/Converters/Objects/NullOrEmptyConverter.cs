using System.Collections;
using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Evaluates whether an <see cref="IEnumerable"/> binding value is <see langword="null"/> or contains no elements,
/// returning the configured true or false result.
/// </summary>
/// <remarks>
/// <para>
/// This converter returns <see cref="TrueFalseConverter{T}.True"/> when the binding value is <see langword="null"/> or
/// empty and <see cref="TrueFalseConverter{T}.False"/> when the sequence contains at least one element.
/// </para>
/// <para>
/// Collections implementing <see cref="ICollection"/> are checked through <see cref="ICollection.Count"/>; other
/// sequences are enumerated until the first element is found. Non-null values that do not implement
/// <see cref="IEnumerable"/> are rejected by the base input conversion with an <see cref="ArgumentException"/>.
/// </para>
/// </remarks>
public class NullOrEmptyConverter : TrueFalseConverter<IEnumerable>
{
    /// <summary>
    /// Selects the true or false result based on whether the sequence is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="value">
    /// The sequence to inspect. When the original binding value is <see langword="null"/>, this parameter is
    /// <see langword="null"/> and the method returns <see cref="TrueFalseConverter{T}.True"/>.
    /// </param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the converter returns the configured result
    /// objects directly.
    /// </param>
    /// <param name="parameter">The optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because emptiness checks do not depend on culture.
    /// </param>
    /// <returns>
    /// <see cref="TrueFalseConverter{T}.True"/> when <paramref name="value"/> is <see langword="null"/> or contains no
    /// elements; otherwise, <see cref="TrueFalseConverter{T}.False"/>.
    /// </returns>
    protected override object? Convert(IEnumerable value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null)
        {
            return True;
        }

        if (value is ICollection collection)
        {
            return collection.Count > 0 ? False : True;
        }

        foreach (object? _ in value)
        {
            return False;
        }

        return True;
    }

    /// <summary>
    /// Preserves <see langword="null"/> inputs and validates non-null inputs as <see cref="IEnumerable"/> values.
    /// </summary>
    /// <param name="value">The raw binding value, which can be <see langword="null"/> or an enumerable sequence.</param>
    /// <returns>
    /// <see langword="null"/> when <paramref name="value"/> is <see langword="null"/>; otherwise, the validated
    /// <see cref="IEnumerable"/> instance.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is not <see langword="null"/> and does not implement
    /// <see cref="IEnumerable"/>.
    /// </exception>
    protected override IEnumerable InputConvert(object? value)
    {
        return value is null ? default! : base.InputConvert(value);
    }
}
