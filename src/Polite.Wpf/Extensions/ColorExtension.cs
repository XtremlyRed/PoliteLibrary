namespace Polite.Wpf;

/// <summary>
/// Provides a XAML markup extension that creates a <see cref="System.Windows.Media.Color"/> from individual alpha, red,
/// green, and blue channel values.
/// </summary>
/// <remarks>
/// Use this extension when a color must be constructed from separate channel values in XAML, for example
/// <c>{wpf:ColorExtension A=255, R=255, G=128, B=0}</c>. The channel values are assigned directly to the corresponding
/// properties of the returned color, and the alpha channel defaults to fully opaque when it is not specified.
/// </remarks>
public class ColorExtension : MarkupExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ColorExtension"/> class with all color channels at their default
    /// values.
    /// </summary>
    /// <remarks>
    /// The <see cref="R"/>, <see cref="G"/>, and <see cref="B"/> channels are <c>0</c>, while <see cref="A"/> is
    /// <c>255</c>, producing an opaque black color until the properties are assigned.
    /// </remarks>
    public ColorExtension() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ColorExtension"/> class with the specified alpha, red, green, and
    /// blue channel values.
    /// </summary>
    /// <param name="a">The alpha channel value, where <c>0</c> is fully transparent and <c>255</c> is fully opaque.</param>
    /// <param name="r">The red channel intensity, from <c>0</c> to <c>255</c>.</param>
    /// <param name="g">The green channel intensity, from <c>0</c> to <c>255</c>.</param>
    /// <param name="b">The blue channel intensity, from <c>0</c> to <c>255</c>.</param>
    public ColorExtension(byte a, byte r, byte g, byte b)
    {
        A = a;
        R = r;
        G = g;
        B = b;
    }

    /// <summary>
    /// Gets or sets the red channel value of the color.
    /// </summary>
    /// <value>
    /// The red intensity, from <c>0</c> to <c>255</c>. The default is <c>0</c>.
    /// </value>
    public byte R { get; set; }

    /// <summary>
    /// Gets or sets the green channel value of the color.
    /// </summary>
    /// <value>
    /// The green intensity, from <c>0</c> to <c>255</c>. The default is <c>0</c>.
    /// </value>
    public byte G { get; set; }

    /// <summary>
    /// Gets or sets the blue channel value of the color.
    /// </summary>
    /// <value>
    /// The blue intensity, from <c>0</c> to <c>255</c>. The default is <c>0</c>.
    /// </value>
    public byte B { get; set; }

    /// <summary>
    /// Gets or sets the alpha channel value of the color.
    /// </summary>
    /// <value>
    /// The opacity of the color, from <c>0</c> (fully transparent) to <c>255</c> (fully opaque). The default is
    /// <c>255</c>.
    /// </value>
    public byte A { get; set; } = 0xff;

    /// <summary>
    /// Creates a <see cref="System.Windows.Media.Color"/> from the current channel values.
    /// </summary>
    /// <param name="serviceProvider">
    /// The service provider supplied by the XAML parser. This implementation does not use it.
    /// </param>
    /// <returns>
    /// A <see cref="System.Windows.Media.Color"/> whose <see cref="System.Windows.Media.Color.A"/>,
    /// <see cref="System.Windows.Media.Color.R"/>, <see cref="System.Windows.Media.Color.G"/>, and
    /// <see cref="System.Windows.Media.Color.B"/> components match <see cref="A"/>, <see cref="R"/>, <see cref="G"/>, and
    /// <see cref="B"/>.
    /// </returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return new Color()
        {
            A = A,
            R = R,
            G = G,
            B = B,
        };
    }
}
