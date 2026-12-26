using System.Windows.Media;

namespace Polite.Wpf;

/// <summary>
/// Provides a XAML markup extension that creates a <see cref="SolidColorBrush"/> from a color and an optional opacity.
/// </summary>
/// <remarks>
/// Use this extension in XAML when a binding or resource cannot supply a brush directly, for example
/// <c>{wpf:SolidColorBrushExtension Color=Red, Opacity=0.5}</c>. Each call to
/// <see cref="ProvideValue(IServiceProvider)"/> returns a new <see cref="SolidColorBrush"/> instance configured with the
/// current <see cref="Color"/> and <see cref="Opacity"/> values.
/// </remarks>
public class SolidColorBrushExtension : MarkupExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SolidColorBrushExtension"/> class with the default color and full
    /// opacity.
    /// </summary>
    /// <remarks>
    /// The <see cref="Color"/> property is left at its default value until it is assigned through a property setter or
    /// constructor argument.
    /// </remarks>
    public SolidColorBrushExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SolidColorBrushExtension"/> class with the specified color.
    /// </summary>
    /// <param name="color">
    /// The <see cref="System.Windows.Media.Color"/> assigned to <see cref="Color"/> and used as the base color of the
    /// generated brush.
    /// </param>
    public SolidColorBrushExtension(Color color)
    {
        Color = color;
    }

    /// <summary>
    /// Gets or sets the color used to create the <see cref="SolidColorBrush"/>.
    /// </summary>
    /// <value>
    /// The brush color. The default is the default <see cref="System.Windows.Media.Color"/> value, which is fully
    /// transparent.
    /// </value>
    public Color Color { get; set; } = default!;

    /// <summary>
    /// Gets or sets the opacity applied to the generated <see cref="SolidColorBrush"/>.
    /// </summary>
    /// <value>
    /// A value from <c>0.0</c> (completely transparent) to <c>1.0</c> (completely opaque). The default is <c>1.0</c>.
    /// </value>
    /// <remarks>
    /// The value is assigned directly to <see cref="SolidColorBrush.Opacity"/>; values outside the conventional range
    /// are handled by WPF's brush rendering rather than by this extension.
    /// </remarks>
    public double Opacity { get; set; } = 1;

    /// <summary>
    /// Creates a <see cref="SolidColorBrush"/> using the current <see cref="Color"/> and <see cref="Opacity"/> values.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser. This implementation does not use it.
    /// </param>
    /// <returns>
    /// A new <see cref="SolidColorBrush"/> whose color is <see cref="Color"/> and whose opacity is
    /// <see cref="Opacity"/>.
    /// </returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return new SolidColorBrush(Color) { Opacity = Opacity };
    }
}
