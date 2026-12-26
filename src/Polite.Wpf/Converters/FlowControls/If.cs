using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Provides a value converter that selects between two values based on a Boolean condition, typically for use in data
/// binding scenarios.
/// </summary>
/// <remarks>The If class is commonly used in XAML-based applications to enable conditional value selection in
/// bindings. By specifying the True and False properties, you can control which value is returned when the bound
/// condition evaluates to true or false. This class implements IValueConverter and is intended for use in frameworks
/// that support dependency properties, such as WPF or Xamarin.Forms.</remarks>
public class If : MarkupExtension, IValueConverter
{
    /// <summary>
    /// Gets or sets the value to use when the condition evaluates to true.
    /// </summary>
    public object? True { get; set; }

    /// <summary>
    /// Gets or sets the value that represents the 'false' state for the associated property or control.
    /// </summary>
    public object? False { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return this;
    }

    /// <summary>
    /// Converts a value to a different type for use in a binding scenario.
    /// </summary>
    /// <remarks>This method is typically called by data binding engines such as WPF or Xamarin.Forms when a
    /// value needs to be converted between the source and target of a binding. Implement this method to provide custom
    /// conversion logic.</remarks>
    /// <param name="value">The value produced by the binding source to be converted.</param>
    /// <param name="targetType">The type to convert the value to.</param>
    /// <param name="parameter">An optional parameter to be used in the converter logic. This value can be null.</param>
    /// <param name="culture">The culture to use in the converter. This is typically used to format the result appropriately for the user's
    /// locale.</param>
    /// <returns>A converted value to be passed to the target dependency property. The return value must be of the type specified
    /// by targetType.</returns>
    /// <exception cref="NotImplementedException">The method is not implemented.</exception>
    object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not bool boolValue)
        {
            throw new NotSupportedException("invalid binding value type,must System.Boolean"); //
        }

        return boolValue ? True! : False!;
    }

    /// <summary>
    /// Executes the convert back operation.
    /// </summary>
    /// <param name="value">The value value supplied to the operation.</param>
    /// <param name="targetType">The target type value supplied to the operation.</param>
    /// <param name="parameter">The parameter value supplied to the operation.</param>
    /// <param name="culture">The culture value supplied to the operation.</param>
    /// <returns>The result produced by the convert back operation.</returns>
    object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
