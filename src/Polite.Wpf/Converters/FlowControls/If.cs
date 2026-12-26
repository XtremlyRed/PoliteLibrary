using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Selects between two configured values based on a boolean binding value, providing inline conditional selection in
/// XAML bindings.
/// </summary>
/// <remarks>
/// <para>
/// This converter is a markup extension and an <see cref="IValueConverter"/>. It can be used directly in a binding
/// expression to return <see cref="True"/> when the bound value is <see langword="true"/> or <see cref="False"/> when
/// it is <see langword="false"/>.
/// </para>
/// <para>
/// The binding value must be a <see cref="bool"/>; any other type causes <see cref="IValueConverter.Convert"/> to
/// throw a <see cref="NotSupportedException"/>.
/// </para>
/// </remarks>
public class If : MarkupExtension, IValueConverter
{
    /// <summary>
    /// Gets or sets the value returned when the bound boolean value is <see langword="true"/>.
    /// </summary>
    /// <value>The object used for the true branch. The default value is <see langword="null"/>.</value>
    public object? True { get; set; }

    /// <summary>
    /// Gets or sets the value returned when the bound boolean value is <see langword="false"/>.
    /// </summary>
    /// <value>The object used for the false branch. The default value is <see langword="null"/>.</value>
    public object? False { get; set; }

    /// <summary>
    /// Returns the current converter instance when the markup extension is evaluated by XAML.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser. It is not used because no external services are required.
    /// </param>
    /// <returns>The current <see cref="If"/> instance, which implements <see cref="IValueConverter"/>.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return this;
    }

    /// <summary>
    /// Selects <see cref="True"/> or <see cref="False"/> according to the boolean binding value.
    /// </summary>
    /// <param name="value">The value produced by the binding source. It must be a <see cref="bool"/>.</param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the configured result object is returned
    /// unchanged.
    /// </param>
    /// <param name="parameter">An optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because this converter performs no formatting.
    /// </param>
    /// <returns>
    /// <see cref="True"/> when <paramref name="value"/> is <see langword="true"/>; otherwise, <see cref="False"/>.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// Thrown when <paramref name="value"/> is not a <see cref="bool"/>.
    /// </exception>
    object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not bool boolValue)
        {
            throw new NotSupportedException("invalid binding value type,must System.Boolean");
        }

        return boolValue ? True! : False!;
    }

    /// <summary>
    /// Does not support converting a value back to the binding source.
    /// </summary>
    /// <param name="value">The value produced by the binding target.</param>
    /// <param name="targetType">The type of the binding source property.</param>
    /// <param name="parameter">The optional converter parameter.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>This method never returns a value.</returns>
    /// <exception cref="NotImplementedException">
    /// Always thrown because <see cref="If"/> supports one-way conversion only.
    /// </exception>
    object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
