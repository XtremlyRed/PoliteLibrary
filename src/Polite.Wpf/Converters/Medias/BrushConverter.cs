using Brush = System.Windows.Media.Brush;
using WpfBrushConverter = System.Windows.Media.BrushConverter;

namespace Polite.Wpf;

/// <summary>
/// Converts a brush string into a WPF <see cref="System.Windows.Media.Brush"/> and caches the parsed result.
/// </summary>
/// <remarks>
/// <para>
/// This converter extends <see cref="MediaConverter{TDefault}"/> and uses the WPF
/// <see cref="System.Windows.Media.BrushConverter"/> to parse strings such as <c>Red</c>, <c>#FF8800</c>, or
/// <c>LinearGradientBrush</c> definitions into <see cref="System.Windows.Media.Brush"/> instances.
/// </para>
/// <para>
/// Parsed brushes are stored in the shared media cache inherited from <see cref="MediaConverter{TDefault}"/>, so
/// repeated conversions of the same string reuse the same brush instance.
/// </para>
/// </remarks>
public class BrushConverter : MediaConverter<Brush>
{
    /// <summary>
    /// Provides the WPF brush parser used to convert brush strings into <see cref="System.Windows.Media.Brush"/>
    /// instances.
    /// </summary>
    private static readonly WpfBrushConverter brushConverter = new();

    /// <summary>
    /// Parses a brush string into a <see cref="System.Windows.Media.Brush"/>.
    /// </summary>
    /// <param name="from">The brush string to parse.</param>
    /// <returns>The parsed <see cref="System.Windows.Media.Brush"/>.</returns>
    /// <exception cref="NotSupportedException">
    /// Thrown when <paramref name="from"/> cannot be converted to a brush by the WPF brush converter.
    /// </exception>
    protected override Brush ConvertFrom(string from)
    {
        return (Brush)brushConverter.ConvertFrom(from)!;
    }
}
