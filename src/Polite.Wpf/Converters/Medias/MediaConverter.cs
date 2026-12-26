using System.Collections.Concurrent;
using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Provides the shared base implementation for converters that parse strings into a cached media value such as a
/// <see cref="System.Windows.Media.Color"/> or <see cref="System.Windows.Media.Brush"/>.
/// </summary>
/// <typeparam name="TDefault">
/// The media value type produced by the converter. It must be a non-nullable type because parsed values are stored in a
/// cache and returned directly.
/// </typeparam>
/// <remarks>
/// <para>
/// Values that already have type <typeparamref name="TDefault"/> are returned unchanged, except for strings. Values of
/// any other type cause the converter to return the fallback configured through <see cref="Null"/>.
/// </para>
/// <para>
/// String values are looked up in a cache shared by all instances of the same closed generic type. Cache misses are
/// parsed by <see cref="ConvertFrom"/> and then stored, so repeated conversions of the same text avoid reparsing.
/// </para>
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class MediaConverter<TDefault> : MarkupExtension, IValueConverter
    where TDefault : notnull
{
    /// <summary>
    /// Caches parsed media values by their original string representation for all converter instances that share the
    /// same <typeparamref name="TDefault"/> type.
    /// </summary>
    private static readonly ConcurrentDictionary<string, TDefault> storages = new();

    /// <summary>
    /// Gets or sets the fallback value returned when the binding value is not a string and not already a
    /// <typeparamref name="TDefault"/> instance.
    /// </summary>
    /// <value>
    /// The fallback object used for <see langword="null"/> or unsupported input values. The default value is
    /// <see langword="null"/>.
    /// </value>
    public object? Null { get; set; }

    /// <summary>
    /// Converts the binding value to the configured media type, returning existing media values unchanged and parsing
    /// strings through the shared cache.
    /// </summary>
    /// <param name="value">
    /// The binding value. It can be an existing <typeparamref name="TDefault"/> instance, a string to parse, or another
    /// value that causes the fallback to be returned.
    /// </param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the converter returns the media value or the
    /// configured fallback directly.
    /// </param>
    /// <param name="parameter">An optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because parsing is delegated to
    /// <see cref="ConvertFrom"/>.
    /// </param>
    /// <returns>
    /// The existing media value when <paramref name="value"/> is already a <typeparamref name="TDefault"/> instance, a
    /// parsed or cached media value when <paramref name="value"/> is a string, or <see cref="Null"/> for all other
    /// inputs.
    /// </returns>
    /// <exception cref="Exception">
    /// Any exception thrown by <see cref="ConvertFrom"/> when the string cannot be parsed propagates to the caller.
    /// </exception>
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
    /// Does not support converting a media value back to its source string.
    /// </summary>
    /// <param name="value">The value produced by the binding target.</param>
    /// <param name="targetType">The type of the binding source property.</param>
    /// <param name="parameter">The optional converter parameter.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>This method never returns a value.</returns>
    /// <exception cref="NotSupportedException">
    /// Always thrown because media converters support one-way conversion only.
    /// </exception>
    object IValueConverter.ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Parses a string into a media value of type <typeparamref name="TDefault"/>.
    /// </summary>
    /// <param name="from">The non-null string to parse.</param>
    /// <returns>The parsed media value. The returned value is cached and reused for the same string.</returns>
    /// <exception cref="Exception">
    /// Implementations can throw exceptions such as <see cref="FormatException"/> when
    /// <paramref name="from"/> is not a valid representation of the target media type.
    /// </exception>
    protected abstract TDefault ConvertFrom(string from);

    /// <summary>
    /// Returns the current converter instance when the markup extension is evaluated by XAML.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser. It is not used because no external services are required.
    /// </param>
    /// <returns>The current converter instance, which implements <see cref="IValueConverter"/>.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return this;
    }
}
