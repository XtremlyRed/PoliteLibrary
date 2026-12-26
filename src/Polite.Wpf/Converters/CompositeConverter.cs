using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Composes a sequence of <see cref="IValueConverter"/> instances and passes a binding value through each converter in
/// order.
/// </summary>
/// <remarks>
/// <para>
/// The value returned by one converter becomes the input for the next converter. Each converter receives the same
/// <c>targetType</c>, <c>parameter</c>, and <c>culture</c> that were supplied to this converter.
/// </para>
/// <para>
/// The <see cref="Converters"/> property is the content and default property, so converters can be declared directly
/// as child elements in XAML. If the collection is empty, the original value is returned unchanged.
/// </para>
/// </remarks>
[ContentProperty(nameof(Converters))]
[DefaultProperty(nameof(Converters))]
public partial class CompositeConverter : ValueConverterBase<object, object>
{
    /// <summary>
    /// Gets the ordered collection of converters that participate in the conversion pipeline.
    /// </summary>
    /// <value>
    /// A <see cref="ConverterCollection"/> containing the converters to invoke. The collection is initialized by the
    /// constructor and is never <see langword="null"/>.
    /// </value>
    /// <remarks>
    /// Converters are executed in collection order. Adding, removing, or reordering items changes the pipeline used by
    /// subsequent conversions.
    /// </remarks>
    public ConverterCollection Converters { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CompositeConverter"/> class with an empty converter pipeline.
    /// </summary>
    public CompositeConverter()
    {
        Converters = new ConverterCollection();
    }

    /// <summary>
    /// Passes the binding value through every converter in <see cref="Converters"/> and returns the final result.
    /// </summary>
    /// <param name="value">The initial value supplied by the binding source.</param>
    /// <param name="targetType">The type of the binding target property, passed to each child converter.</param>
    /// <param name="parameter">The optional converter parameter, passed to each child converter.</param>
    /// <param name="culture">The culture associated with the binding, passed to each child converter.</param>
    /// <returns>
    /// The value produced by the last converter in the pipeline, or the original <paramref name="value"/> when the
    /// pipeline is empty.
    /// </returns>
    protected sealed override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        object? concurrent = value;

        foreach (IValueConverter item in Converters)
        {
            concurrent = item.Convert(concurrent, targetType, parameter, culture);
        }

        return concurrent!;
    }

    /// <summary>
    /// Accepts any binding value without type validation, including <see langword="null"/>.
    /// </summary>
    /// <param name="value">The raw value supplied by the binding source.</param>
    /// <returns>The original <paramref name="value"/> unchanged.</returns>
    /// <remarks>
    /// This override prevents <see cref="ValueConverterBase{TInput, TParameter}"/> from rejecting values because the
    /// composite converter intentionally supports arbitrary input types.
    /// </remarks>
    protected sealed override object InputConvert(object? value)
    {
        return value!;
    }

    /// <summary>
    /// Represents a mutable, ordered collection of <see cref="IValueConverter"/> instances used by
    /// <see cref="CompositeConverter"/>.
    /// </summary>
    /// <remarks>
    /// The collection inherits standard <see cref="Collection{T}"/> behavior and is exposed through
    /// <see cref="Converters"/> so converters can be added in XAML or code.
    /// </remarks>
    public sealed class ConverterCollection : Collection<IValueConverter> { }
}



/// <summary>
/// Writes a diagnostic message to the trace output when a debugger is attached and returns the binding value unchanged.
/// </summary>
/// <remarks>
/// <para>
/// This converter is intended for troubleshooting bindings. It does not modify the value flowing through the binding,
/// so it can be inserted into a binding pipeline without affecting the displayed result.
/// </para>
/// <para>
/// Trace output is produced only when <see cref="Debugger.IsAttached"/> is <see langword="true"/>. The
/// <see cref="Message"/> property is used as a composite format string, and the formatted value is supplied as the
/// first format argument.
/// </para>
/// </remarks>
public class DebugConverter : IValueConverter
{

    /// <summary>
    /// Gets or sets the composite format string used to build the trace message.
    /// </summary>
    /// <value>
    /// A format string passed to <see cref="string.Format(string, object?)"/> with the converted binding value as the
    /// first argument. The default value is <see langword="null"/> and should be set before use when a debugger is
    /// attached.
    /// </value>
    public string Message { get; set; } = default!;
    /// <summary>
    /// Gets or sets the format string applied when the binding value implements <see cref="IFormattable"/>.
    /// </summary>
    /// <value>
    /// A standard or custom format string passed to <see cref="IFormattable.ToString(string?, IFormatProvider?)"/>. The
    /// default value is <see langword="null"/>.
    /// </value>
    public string Format { get; set; } = default!;


    /// <summary>
    /// Writes a formatted diagnostic message to the trace output when a debugger is attached and returns the original
    /// binding value.
    /// </summary>
    /// <param name="value">The value produced by the binding source.</param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the value is returned unchanged.
    /// </param>
    /// <param name="parameter">An optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. The current culture is used when formatting
    /// <see cref="IFormattable"/> values.
    /// </param>
    /// <returns>The original <paramref name="value"/> unchanged.</returns>
    /// <exception cref="FormatException">
    /// Thrown when <see cref="Message"/> is not a valid composite format string.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when a debugger is attached and <see cref="Message"/> is <see langword="null"/>.
    /// </exception>
    object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (Debugger.IsAttached)
        {
            var message = value is IFormattable formattable ? formattable.ToString(Format, CultureInfo.CurrentCulture) : value.ToString();

            message = string.Format(Message, message);

            Trace.WriteLine(message);
        }

        return value;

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
    /// Always thrown because <see cref="DebugConverter"/> is a one-way diagnostic converter.
    /// </exception>
    object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}