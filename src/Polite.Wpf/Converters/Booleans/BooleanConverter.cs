using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Converts a <see cref="bool"/> binding value into one of two caller-defined result objects.
/// </summary>
/// <remarks>
/// <para>
/// This converter evaluates the incoming boolean value and returns <see cref="TrueFalseConverter{T}.True"/> when the
/// value is <see langword="true"/>, or <see cref="TrueFalseConverter{T}.False"/> when it is
/// <see langword="false"/>. It is commonly used to map a boolean binding to arbitrary target values such as strings,
/// brushes, or <see cref="System.Windows.Visibility"/> values.
/// </para>
/// <para>
/// The converter can be used directly in XAML because it derives from <see cref="System.Windows.Markup.MarkupExtension"/>.
/// </para>
/// </remarks>
public class BooleanConverter : TrueFalseConverter<bool>
{
    /// <summary>
    /// Selects the configured result object based on the value of the boolean binding.
    /// </summary>
    /// <param name="value">The boolean value supplied by the binding source.</param>
    /// <param name="targetType">
    /// The type of the binding target property. This converter does not inspect the target type and returns the
    /// configured <see cref="TrueFalseConverter{T}.True"/> or <see cref="TrueFalseConverter{T}.False"/> object as-is.
    /// </param>
    /// <param name="parameter">
    /// An optional converter parameter. It is ignored by this converter.
    /// </param>
    /// <param name="culture">
    /// The culture associated with the binding. It is ignored because this converter performs no parsing or formatting.
    /// </param>
    /// <returns>
    /// <see cref="TrueFalseConverter{T}.True"/> when <paramref name="value"/> is <see langword="true"/>; otherwise,
    /// <see cref="TrueFalseConverter{T}.False"/>.
    /// </returns>
    protected override object? Convert(bool value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value ? True : False;
    }
}
