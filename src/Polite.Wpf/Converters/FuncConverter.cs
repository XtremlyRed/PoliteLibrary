using System.Diagnostics;
using System.Globalization;
using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Adapts a delegate to the <see cref="IValueConverter"/> interface so conversion logic can be supplied inline without
/// declaring a dedicated converter class.
/// </summary>
/// <remarks>
/// <para>
/// A <see cref="FuncConverter"/> is created with one of two delegate shapes: a full delegate that receives the value,
/// target type, converter parameter, and culture, or a shorter delegate that receives the value, target type, and
/// converter parameter.
/// </para>
/// <para>
/// The converter supports one-way conversion only. If no delegate was supplied, conversion returns the framework's
/// unset value where available; otherwise it throws <see cref="NotImplementedException"/>.
/// </para>
/// </remarks>
public class FuncConverter : IValueConverter
{
    /// <summary>
    /// Stores the full conversion delegate supplied to the constructor.
    /// </summary>
    /// <remarks>
    /// When present, this delegate takes precedence over <see cref="converter2"/> and receives the binding value, target
    /// type, converter parameter, and culture.
    /// </remarks>
    [DebuggerBrowsable(Never)]
    private readonly Func<object, Type, object, CultureInfo, object>? converter1;

    /// <summary>
    /// Stores the shortened conversion delegate supplied to the constructor.
    /// </summary>
    /// <remarks>
    /// This delegate receives the binding value, target type, and converter parameter, but not the culture. It is used
    /// only when <see cref="converter1"/> is <see langword="null"/>.
    /// </remarks>
    [DebuggerBrowsable(Never)]
    private readonly Func<object, Type, object, object>? converter2;

    /// <summary>
    /// Initializes a new instance of the <see cref="FuncConverter"/> class using a culture-aware conversion delegate.
    /// </summary>
    /// <param name="converter1">
    /// The delegate that converts the binding value using the target type, converter parameter, and culture.
    /// </param>
    public FuncConverter(Func<object, Type, object, CultureInfo, object> converter1)
    {
        this.converter1 = converter1;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FuncConverter"/> class using a conversion delegate without culture
    /// information.
    /// </summary>
    /// <param name="converter2">
    /// The delegate that converts the binding value using the target type and converter parameter.
    /// </param>
    public FuncConverter(Func<object, Type, object, object> converter2)
    {
        this.converter2 = converter2;
    }

    /// <summary>
    /// Invokes the configured conversion delegate.
    /// </summary>
    /// <param name="value">The value produced by the binding source.</param>
    /// <param name="targetType">The type of the binding target property.</param>
    /// <param name="parameter">The optional converter parameter.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>
    /// The value returned by the configured delegate, or the framework's unset value when no delegate is available in
    /// supported frameworks.
    /// </returns>
    /// <exception cref="NotImplementedException">
    /// Thrown when no delegate was configured and the current framework has no unset-value fallback.
    /// </exception>
    object IValueConverter.Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (converter1 is not null)
        {
            return converter1(value!, targetType, parameter!, culture);
        }

        if (converter2 is not null)
        {
            return converter2(value!, targetType, parameter!);
        }
#if __WPF__
        return DependencyProperty.UnsetValue;
#elif __AVALONIA__
        return AvaloniaProperty.UnsetValue;
#elif __MAUI__
        return BindableProperty.UnsetValue;
#endif

        throw new NotImplementedException();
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
    /// Always thrown because <see cref="FuncConverter"/> supports one-way conversion only.
    /// </exception>
    object IValueConverter.ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Converts a culture-aware delegate into a <see cref="FuncConverter"/> instance.
    /// </summary>
    /// <param name="converter1">
    /// The delegate that converts a value using the target type, converter parameter, and culture.
    /// </param>
    /// <returns>A new <see cref="FuncConverter"/> that invokes <paramref name="converter1"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="converter1"/> is <see langword="null"/>.
    /// </exception>
    public static implicit operator FuncConverter(Func<object, Type, object, CultureInfo, object> converter1)
    {
        _ = converter1 ?? throw new ArgumentNullException(nameof(converter1));

        return new FuncConverter(converter1);
    }

    /// <summary>
    /// Converts a delegate without culture information into a <see cref="FuncConverter"/> instance.
    /// </summary>
    /// <param name="converter2">
    /// The delegate that converts a value using the target type and converter parameter.
    /// </param>
    /// <returns>A new <see cref="FuncConverter"/> that invokes <paramref name="converter2"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="converter2"/> is <see langword="null"/>.
    /// </exception>
    public static implicit operator FuncConverter(Func<object, Type, object, object> converter2)
    {
        _ = converter2 ?? throw new ArgumentNullException(nameof(converter2));

        return new FuncConverter(converter2);
    }

    /// <summary>
    /// Creates a new converter backed by a delegate without culture information.
    /// </summary>
    /// <param name="converter2">
    /// The delegate that converts a value using the target type and converter parameter.
    /// </param>
    /// <returns>A new <see cref="FuncConverter"/> that invokes <paramref name="converter2"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="converter2"/> is <see langword="null"/>.
    /// </exception>
    public static IValueConverter Create(Func<object, Type, object, object> converter2)
    {
        _ = converter2 ?? throw new ArgumentNullException(nameof(converter2));

        return new FuncConverter(converter2);
    }

    /// <summary>
    /// Creates a new converter backed by a culture-aware delegate.
    /// </summary>
    /// <param name="converter1">
    /// The delegate that converts a value using the target type, converter parameter, and culture.
    /// </param>
    /// <returns>A new <see cref="FuncConverter"/> that invokes <paramref name="converter1"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="converter1"/> is <see langword="null"/>.
    /// </exception>
    public static IValueConverter Create(Func<object, Type, object, CultureInfo, object> converter1)
    {
        _ = converter1 ?? throw new ArgumentNullException(nameof(converter1));

        return new FuncConverter(converter1);
    }
}
