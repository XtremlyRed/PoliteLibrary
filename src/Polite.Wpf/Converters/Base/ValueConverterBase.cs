using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Provides a strongly typed base class for value converters that are also usable directly as XAML markup extensions.
/// </summary>
/// <typeparam name="Input">
/// The expected type of the binding value. The framework calls <see cref="InputConvert"/> to validate and convert the
/// incoming <see cref="object"/> to this type before invoking the conversion logic.
/// </typeparam>
/// <typeparam name="InputParameter">
/// The expected type of the converter parameter. The framework calls <see cref="InputParameterConvert"/> to validate
/// and convert the incoming parameter to this type before invoking the conversion logic.
/// </typeparam>
/// <remarks>
/// <para>
/// This class bridges the untyped <see cref="IValueConverter"/> contract and strongly typed converter implementations.
/// It validates binding values and converter parameters once, then delegates the actual conversion to the protected
/// <see cref="Convert"/> method.
/// </para>
/// <para>
/// Because the class derives from <see cref="MarkupExtension"/> and returns itself from
/// <see cref="ProvideValue"/>, converters can be referenced directly in XAML as markup extensions or assigned to
/// <see cref="System.Windows.Data.Binding.Converter"/> instances.
/// </para>
/// </remarks>
[MarkupExtensionReturnType(typeof(IValueConverter))]
public abstract partial class ValueConverterBase<Input, InputParameter> : MarkupExtension, IValueConverter
{
    /// <summary>
    /// Performs the converter-specific conversion after the binding value and parameter have been validated and
    /// converted to their strongly typed representations.
    /// </summary>
    /// <param name="value">
    /// The strongly typed value received from the binding source. If the original binding value was
    /// <see langword="null"/>, this parameter receives the default value for <typeparamref name="Input"/>.
    /// </param>
    /// <param name="targetType">
    /// The type of the binding target property. Converters can use this information to choose an appropriate output
    /// representation.
    /// </param>
    /// <param name="parameter">
    /// The optional converter parameter after conversion to <typeparamref name="InputParameter"/>. If no parameter was
    /// supplied, this value is the default value for <typeparamref name="InputParameter"/>.
    /// </param>
    /// <param name="culture">
    /// The culture associated with the binding, which can be used for culture-aware formatting or parsing.
    /// </param>
    /// <returns>
    /// The converted value to be assigned to the binding target, or <see langword="null"/> when no value is produced.
    /// </returns>
    protected abstract object? Convert(Input value, Type targetType, InputParameter? parameter, CultureInfo culture);

    /// <summary>
    /// Implements <see cref="IValueConverter.Convert"/> by normalizing the untyped binding value and parameter before
    /// calling the strongly typed conversion method.
    /// </summary>
    /// <param name="value">The raw value supplied by the binding source.</param>
    /// <param name="targetType">The type of the binding target property.</param>
    /// <param name="parameter">The raw converter parameter supplied by the binding, or <see langword="null"/>.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>The value returned by the derived converter implementation.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown by <see cref="InputConvert"/> or <see cref="InputParameterConvert"/> when the supplied value or
    /// parameter cannot be converted to the expected type.
    /// </exception>
    object? IValueConverter.Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        Input? targetValue = InputConvert(value);
        InputParameter? targetParameter = InputParameterConvert(parameter);
        return Convert(targetValue, targetType, targetParameter, culture);
    }

    /// <summary>
    /// Validates and converts a raw binding value to the expected input type.
    /// </summary>
    /// <param name="value">The raw value supplied by the binding source.</param>
    /// <returns>
    /// The converted value when <paramref name="value"/> is an instance of <typeparamref name="Input"/>; otherwise,
    /// the default value for <typeparamref name="Input"/> when <paramref name="value"/> is <see langword="null"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is not <see langword="null"/> and cannot be assigned to
    /// <typeparamref name="Input"/>.
    /// </exception>
    /// <remarks>
    /// Derived converters can override this method when they need to accept <see langword="null"/> values or perform
    /// custom normalization before the conversion runs.
    /// </remarks>
    protected virtual Input InputConvert(object? value)
    {
        return value is null ? default!
            : value is not Input targetValue ? throw new ArgumentException($"current value type is not {typeof(Input).FullName}")
            : targetValue;
    }

    /// <summary>
    /// Validates and converts a raw converter parameter to the expected parameter type.
    /// </summary>
    /// <param name="value">The raw parameter supplied by the binding, or <see langword="null"/>.</param>
    /// <returns>
    /// The converted parameter when <paramref name="value"/> is an instance of <typeparamref name="InputParameter"/>;
    /// otherwise, the default value for <typeparamref name="InputParameter"/> when <paramref name="value"/> is
    /// <see langword="null"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is not <see langword="null"/> and cannot be assigned to
    /// <typeparamref name="InputParameter"/>.
    /// </exception>
    /// <remarks>
    /// Derived converters can override this method when they need to accept <see langword="null"/> parameters or
    /// normalize parameter values before conversion.
    /// </remarks>
    protected virtual InputParameter InputParameterConvert(object? value)
    {
        return value is null ? default!
            : value is not InputParameter targetValue ? throw new ArgumentException($"current parameter value type is not {typeof(InputParameter).FullName}")
            : targetValue;
    }

    /// <summary>
    /// Attempts to convert a value back to its source representation.
    /// </summary>
    /// <param name="value">The value produced by the binding target.</param>
    /// <param name="targetType">The type of the binding source property.</param>
    /// <param name="parameter">The optional converter parameter.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>This base implementation never returns a value because it always throws.</returns>
    /// <exception cref="NotSupportedException">
    /// Always thrown by the default implementation. Derived converters that support two-way binding should override
    /// this method.
    /// </exception>
    protected virtual object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Implements <see cref="IValueConverter.ConvertBack"/> and delegates the operation to the overridable
    /// <see cref="ConvertBack"/> method.
    /// </summary>
    /// <param name="value">The value produced by the binding target.</param>
    /// <param name="targetType">The type of the binding source property.</param>
    /// <param name="parameter">The optional converter parameter.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>The value produced by the derived <see cref="ConvertBack"/> implementation.</returns>
    /// <exception cref="NotSupportedException">
    /// Thrown when the converter does not support converting values back to the binding source.
    /// </exception>
    object? IValueConverter.ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return ConvertBack(value, targetType, parameter, culture);
    }

    /// <summary>
    /// Returns the converter instance itself when the markup extension is evaluated by XAML.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser. It is not used because the converter needs no external
    /// services.
    /// </param>
    /// <returns>The current converter instance, which implements <see cref="IValueConverter"/>.</returns>
    /// <remarks>
    /// Returning <see langword="this"/> allows the converter to be used directly as a markup extension, for example
    /// <c>{polite:BooleanConverter True=Visible, False=Collapsed}</c>.
    /// </remarks>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return this;
    }
}
