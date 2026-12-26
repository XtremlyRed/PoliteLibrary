namespace Polite.Wpf;

/// <summary>
/// Converts an enum value to the text declared by a <see cref="System.ComponentModel.DescriptionAttribute"/> on the
/// matching enum field.
/// </summary>
/// <remarks>
/// <para>
/// The converter uses <see cref="System.ComponentModel.DescriptionAttribute.Description"/> as the display text. When
/// the field has no <see cref="System.ComponentModel.DescriptionAttribute"/> or its description is
/// <see langword="null"/>, the base converter falls back to the enum field name.
/// </para>
/// <para>
/// The converter can be used directly as a markup extension in XAML bindings, or through the shared
/// <see cref="Converters.GetEnumDescription"/> instance.
/// </para>
/// </remarks>
public class EnumDescriptionConverter : EnumConverter<DescriptionAttribute>
{
    /// <summary>
    /// Gets a selector that returns the description text from a <see cref="System.ComponentModel.DescriptionAttribute"/>.
    /// </summary>
    /// <value>
    /// A delegate that returns <see cref="System.ComponentModel.DescriptionAttribute.Description"/> when the attribute
    /// is present, or <see langword="null"/> when the attribute is missing.
    /// </value>
    protected override Func<DescriptionAttribute?, string?> DisplaySelector => i => i?.Description;
}
