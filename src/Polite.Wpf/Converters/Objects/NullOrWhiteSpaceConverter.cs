using System.Globalization;

namespace Polite.Wpf;

/// <summary>
/// Evaluates whether a string binding value is <see langword="null"/>, empty, or composed entirely of white-space
/// characters, returning the configured true or false result.
/// </summary>
/// <remarks>
/// <para>
/// This converter returns <see cref="TrueFalseConverter{T}.True"/> when the binding value is <see langword="null"/>,
/// empty, or consists only of white-space characters. It returns <see cref="TrueFalseConverter{T}.False"/> when the
/// value contains at least one non-whitespace character.
/// </para>
/// <para>
/// The converter expects a <see cref="string"/> value. Non-null values of other types are rejected by the base input
/// conversion with an <see cref="ArgumentException"/>.
/// </para>
/// </remarks>
public class NullOrWhiteSpaceConverter : TrueFalseConverter<string>
{
    /// <summary>
    /// Preserves <see langword="null"/> inputs and validates non-null inputs as strings.
    /// </summary>
    /// <param name="value">The raw binding value, which can be <see langword="null"/> or a string.</param>
    /// <returns>
    /// <see langword="null"/> when <paramref name="value"/> is <see langword="null"/>; otherwise, the validated
    /// string value.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is not <see langword="null"/> and is not a <see cref="string"/>.
    /// </exception>
    protected override string InputConvert(object? value)
    {
        return value is null ? default! : base.InputConvert(value);
    }

    /// <summary>
    /// Selects the true or false result based on whether the string is <see langword="null"/>, empty, or
    /// white-space only.
    /// </summary>
    /// <param name="value">
    /// The string to evaluate. When the original binding value is <see langword="null"/>, this parameter is
    /// <see langword="null"/> and the method returns <see cref="TrueFalseConverter{T}.True"/>.
    /// </param>
    /// <param name="targetType">
    /// The type of the binding target property. It is not used because the converter returns the configured result
    /// objects directly.
    /// </param>
    /// <param name="parameter">The optional converter parameter. It is not used by this converter.</param>
    /// <param name="culture">
    /// The culture associated with the binding. It is not used because white-space checks do not depend on culture.
    /// </param>
    /// <returns>
    /// <see cref="TrueFalseConverter{T}.True"/> when <paramref name="value"/> is <see langword="null"/>, empty, or
    /// contains only white-space characters; otherwise, <see cref="TrueFalseConverter{T}.False"/>.
    /// </returns>
    protected override object? Convert(string value, Type targetType, object? parameter, CultureInfo culture)
    {
        return string.IsNullOrWhiteSpace(value) == false ? False : True;
    }
}
