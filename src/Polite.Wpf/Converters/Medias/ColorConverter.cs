namespace Polite.Wpf;

/// <summary>
/// Converts a color string into a WPF <see cref="Color"/> and caches the parsed result.
/// </summary>
/// <remarks>
/// <para>
/// This converter extends <see cref="MediaConverter{TDefault}"/> and uses
/// <see cref="System.Windows.Media.ColorConverter.ConvertFromString(string)"/> to parse color names such as
/// <c>Red</c> and hexadecimal values such as <c>#FF8800</c> into <see cref="Color"/> values.
/// </para>
/// <para>
/// Parsed colors are stored in the shared media cache inherited from <see cref="MediaConverter{TDefault}"/>, so
/// repeated conversions of the same string reuse the same color value.
/// </para>
/// </remarks>
public class ColorConverter : MediaConverter<Color>
{
    /// <summary>
    /// Parses a color string into a <see cref="Color"/>.
    /// </summary>
    /// <param name="from">The color string to parse.</param>
    /// <returns>The parsed <see cref="Color"/> value.</returns>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="from"/> is not a valid WPF color representation.
    /// </exception>
    protected override Color ConvertFrom(string from)
    {
        return (Color)System.Windows.Media.ColorConverter.ConvertFromString(from);
    }
}
