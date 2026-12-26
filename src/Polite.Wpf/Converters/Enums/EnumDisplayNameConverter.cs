namespace Polite.Wpf;

/// <summary>
/// Converts an enum value to the text declared by a <see cref="System.ComponentModel.DisplayNameAttribute"/> on the
/// matching enum field.
/// </summary>
/// <remarks>
/// <para>
/// The converter uses <see cref="System.ComponentModel.DisplayNameAttribute.DisplayName"/> as the display text. When
/// the field has no <see cref="System.ComponentModel.DisplayNameAttribute"/> or its display name is
/// <see langword="null"/>, the base converter falls back to the enum field name.
/// </para>
/// <para>
/// The converter can be used directly as a markup extension in XAML bindings, or through the shared
/// <see cref="Converters.GetEnumDisplayName"/> instance.
/// </para>
/// </remarks>
public class EnumDisplayNameConverter : EnumConverter<DisplayNameAttribute>
{
    /// <summary>
    /// Gets a selector that returns the display name from a
    /// <see cref="System.ComponentModel.DisplayNameAttribute"/>.
    /// </summary>
    /// <value>
    /// A delegate that returns <see cref="System.ComponentModel.DisplayNameAttribute.DisplayName"/> when the attribute
    /// is present, or <see langword="null"/> when the attribute is missing.
    /// </value>
    protected override Func<DisplayNameAttribute?, string?> DisplaySelector => i => i?.DisplayName;
}
