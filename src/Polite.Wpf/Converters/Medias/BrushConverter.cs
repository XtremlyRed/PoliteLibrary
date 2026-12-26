using Brush = System.Windows.Media.Brush;
using WpfBrushConverter = System.Windows.Media.BrushConverter;

namespace Polite.Wpf;

/// <summary>
/// Converts a string representation of a color into a Brush object based on the platform. Supports WPF, Avalonia, and
/// MAUI.
/// </summary>
public class BrushConverter : MediaConverter<Brush>
{
    /// <summary>
    /// A static instance of the WPF brush converter used for converting string representations of brushes to Brush
    /// objects.
    /// </summary>
    private static readonly WpfBrushConverter brushConverter = new();

    /// <summary>
    /// Converts a string representation of a color into a Brush object based on the platform.
    /// </summary>
    /// <param name="from">The string representation of a color to be converted into a Brush.</param>
    /// <returns>A Brush object that represents the specified color.</returns>
    protected override Brush ConvertFrom(string from)
    {
        return (Brush)brushConverter.ConvertFrom(from)!;
    }
}
