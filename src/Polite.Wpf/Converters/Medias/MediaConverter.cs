using System.Collections.Concurrent;
using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Abstract class for converting string values into a target media type using a shared cache.
/// </summary>
/// <typeparam name="TDefault">Represents the type that will be converted to and used for the null fallback.</typeparam>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class MediaConverter<TDefault> : MarkupExtension, IValueConverter
    where TDefault : notnull
{
    private static readonly ConcurrentDictionary<string, TDefault> storages = new();

    /// <summary>
    /// Represents a fallback value returned when the input is null or cannot be converted.
    /// </summary>
    public object? Null { get; set; }

    /// <summary>
    /// Converts a value into the target media type using a shared cache.
    /// </summary>
    /// <param name="value">The input value to be converted, which should be a string or the target type.</param>
    /// <param name="targetType">Specifies the type to which the input value should be converted.</param>
    /// <param name="parameter">An optional parameter that can be used to influence the conversion process.</param>
    /// <param name="culture">Provides culture-specific information that may affect the conversion.</param>
    /// <returns>Returns the converted value of type <typeparamref name="TDefault"/> or the configured fallback.</returns>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is TDefault @default && value is not string)
        {
            return @default;
        }
        if (value is not string fromValue)
        {
            return Null!;
        }

        if (storages.TryGetValue(fromValue, out TDefault? targetValue) == false)
        {
            targetValue = ConvertFrom(fromValue);
            storages[fromValue] = targetValue!;
        }

        return targetValue!;
    }

    /// <summary>
    /// Converts a value back to its original form based on the target type and other parameters.
    /// </summary>
    /// <param name="value">The value to be converted back to its original form.</param>
    /// <param name="targetType">Specifies the type to which the value should be converted.</param>
    /// <param name="parameter">Provides additional information for the conversion process.</param>
    /// <param name="culture">Indicates the culture-specific information for the conversion.</param>
    /// <returns>This method does not return a value as it always throws an exception.</returns>
    /// <exception cref="NotSupportedException">Thrown because the conversion back is not supported.</exception>
    object IValueConverter.ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="from"></param>
    /// <returns></returns>
    protected abstract TDefault ConvertFrom(string from);

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return this;
    }
}
