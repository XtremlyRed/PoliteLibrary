using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Polite.Wpf;

/// <summary>
/// Writes binding values to the trace output for diagnostic purposes while passing the value through unchanged.
/// </summary>
/// <remarks>
/// <para>
/// This converter is intended for troubleshooting bindings. When <see cref="Printable"/> is <see langword="true"/>,
/// each converted value is formatted and written through <see cref="Trace.WriteLine(object?)"/>. The original binding
/// value is always returned, so enabling or disabling tracing does not change the visual or data result.
/// </para>
/// <para>
/// By default, values are written directly. Call <see cref="SetObjectToStringConverter"/> once to supply a shared
/// formatter that produces a custom string representation for traced objects. The formatter is static and is shared
/// by all <see cref="PrintConverter"/> instances.
/// </para>
/// </remarks>
public class PrintConverter : IValueConverter
{
    /// <summary>
    /// Stores the optional shared formatter used to convert traced values into strings. The field is hidden from
    /// debugger variable views because it is an implementation detail.
    /// </summary>
    [DebuggerBrowsable(Never)]
    static Func<object, string>? func;

    /// <summary>
    /// Sets the shared formatter that produces the text written to trace output for each converted value.
    /// </summary>
    /// <param name="func">
    /// The formatter that receives the binding value and returns its display string. It replaces any previously
    /// configured formatter.
    /// </param>
    /// <remarks>
    /// The formatter is used only when <see cref="Printable"/> is <see langword="true"/>. Passing
    /// <see langword="null"/> is not expected and disables custom formatting if it occurs.
    /// </remarks>
    public static void SetObjectToStringConverter(Func<object, string> func)
    {
        PrintConverter.func = func;
    }

    /// <summary>
    /// Gets or sets a value indicating whether converted values are written to trace output.
    /// </summary>
    /// <value>
    /// <see langword="true"/> to write each converted value to trace output; otherwise, <see langword="false"/>.
    /// The default value is <see langword="false"/>, which disables trace output.
    /// </value>
    public bool Printable { get; set; }

    /// <summary>
    /// Optionally writes the binding value to trace output and returns the value unchanged.
    /// </summary>
    /// <param name="value">
    /// The binding value to trace and pass through. It can be any object, including <see langword="null"/>.
    /// </param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the value is passed through unchanged.
    /// </param>
    /// <param name="parameter">The optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because tracing does not perform culture-aware
    /// formatting.
    /// </param>
    /// <returns>The original <paramref name="value"/>, unchanged.</returns>
    /// <exception cref="Exception">
    /// Any exception thrown by the formatter configured through <see cref="SetObjectToStringConverter"/> propagates to
    /// the caller.
    /// </exception>
    /// <remarks>
    /// When <see cref="Printable"/> is <see langword="true"/>, the configured formatter is invoked with
    /// <paramref name="value"/> and its result is written to trace output. If no formatter is configured or the
    /// formatter returns <see langword="null"/>, the original value is written instead.
    /// </remarks>
    object? IValueConverter.Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (Printable)
        {
            var display = func?.Invoke(value!) ?? value;
            Trace.WriteLine(display);
        }

        return value;
    }

    /// <summary>
    /// Returns the value unchanged when converting from the binding target back to the source.
    /// </summary>
    /// <param name="value">The value produced by the binding target.</param>
    /// <param name="targetType">The type of the binding source property.</param>
    /// <param name="parameter">The optional converter parameter.</param>
    /// <param name="culture">The culture associated with the binding.</param>
    /// <returns>The original <paramref name="value"/>, unchanged.</returns>
    object? IValueConverter.ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value;
    }
}
