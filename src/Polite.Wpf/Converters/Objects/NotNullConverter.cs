using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Evaluates whether a binding value is not <see langword="null"/> and returns the configured
/// <see cref="TrueFalseConverter{T}.True"/> or <see cref="TrueFalseConverter{T}.False"/> result.
/// </summary>
/// <remarks>
/// <para>
/// This converter accepts values of any type, including <see langword="null"/>. It returns
/// <see cref="TrueFalseConverter{T}.True"/> when the value is not <see langword="null"/> and
/// <see cref="TrueFalseConverter{T}.False"/> when the value is <see langword="null"/>.
/// </para>
/// <para>
/// The <c>True</c> and <c>False</c> properties can be set in XAML to any object, such as
/// <see cref="bool"/>, <see cref="string"/>, or <see cref="System.Windows.Visibility"/> values.
/// </para>
/// </remarks>
public class NotNullConverter : TrueFalseConverter<object>
{
    /// <summary>
    /// Selects the true or false result based on whether the binding value is not <see langword="null"/>.
    /// </summary>
    /// <param name="value">The binding value to evaluate for non-nullness.</param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the converter returns the configured result
    /// objects directly.
    /// </param>
    /// <param name="parameter">The optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because the null check does not depend on culture.
    /// </param>
    /// <returns>
    /// <see cref="TrueFalseConverter{T}.True"/> when <paramref name="value"/> is not <see langword="null"/>; otherwise,
    /// <see cref="TrueFalseConverter{T}.False"/>.
    /// </returns>
    protected override object? Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is not null ? True : False;
    }

    /// <summary>
    /// Passes the raw binding value through to the conversion method so it can be checked for nullness.
    /// </summary>
    /// <param name="value">The raw binding value, which can be any object or <see langword="null"/>.</param>
    /// <returns>The original <paramref name="value"/>, including <see langword="null"/>.</returns>
    protected override object InputConvert(object? value)
    {
        return value!;
    }
}
