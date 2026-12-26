using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Exposes ready-to-use, shared converter instances for common boolean, comparison, null-check, enum, color, and
/// visibility scenarios.
/// </summary>
/// <remarks>
/// <para>
/// The static fields in this class are intended for reuse in XAML bindings and code-behind. Each field holds a
/// preconfigured converter instance, so callers do not need to create and configure a new converter for every binding.
/// </para>
/// <para>
/// Fields that return boolean results use the shared <see cref="TrueObject"/> and <see cref="FalseObject"/> instances
/// for their true and false outcomes. Fields whose names end with <c>ToVisibility</c> return
/// <see cref="Visibility.Visible"/> or <see cref="Visibility.Collapsed"/> in WPF or MAUI builds.
/// </para>
/// </remarks>
public static partial class Converters
{
    /// <summary>
    /// Stores a boxed <see langword="true"/> value used as the true result by the predefined boolean converters.
    /// </summary>
    private static readonly object TrueObject = true;

    /// <summary>
    /// Stores a boxed <see langword="false"/> value used as the false result by the predefined boolean converters.
    /// </summary>
    private static readonly object FalseObject = false;

    /// <summary>
    /// Gets a converter that inverts a boolean binding value.
    /// </summary>
    /// <remarks>
    /// A <see langword="true"/> input returns <see langword="false"/>, and a <see langword="false"/> input returns
    /// <see langword="true"/>.
    /// </remarks>
    public static readonly BooleanConverter BooleanReverse = new() { True = FalseObject, False = TrueObject };

    /// <summary>
    /// Gets a converter that returns the <see cref="System.ComponentModel.DescriptionAttribute.Description"/> value of
    /// an enum field.
    /// </summary>
    /// <remarks>
    /// When the enum field has no <see cref="System.ComponentModel.DescriptionAttribute"/> or its description is
    /// <see langword="null"/>, the converter returns the enum field name.
    /// </remarks>
    public static readonly EnumDescriptionConverter GetEnumDescription = new();

    /// <summary>
    /// Gets a converter that returns the <see cref="System.ComponentModel.DisplayNameAttribute.DisplayName"/> value of
    /// an enum field.
    /// </summary>
    /// <remarks>
    /// When the enum field has no <see cref="System.ComponentModel.DisplayNameAttribute"/> or its display name is
    /// <see langword="null"/>, the converter returns the enum field name.
    /// </remarks>
    public static readonly EnumDisplayNameConverter GetEnumDisplayName = new();

    /// <summary>
    /// Gets a converter that returns <see langword="true"/> when a value is <see langword="null"/> or empty, and
    /// <see langword="false"/> otherwise.
    /// </summary>
    public static readonly NullOrEmptyConverter IsNullOrEmpty = new() { True = TrueObject, False = FalseObject };

    /// <summary>
    /// Gets a converter that returns <see langword="true"/> when a value is neither <see langword="null"/> nor empty,
    /// and <see langword="false"/> otherwise.
    /// </summary>
    public static readonly NotNullOrEmptyConverter IsNotNullOrEmpty = new() { True = TrueObject, False = FalseObject };

    /// <summary>
    /// Gets a converter that returns <see langword="true"/> when a value is <see langword="null"/>, empty, or consists
    /// only of white-space characters, and <see langword="false"/> otherwise.
    /// </summary>
    public static readonly NullOrWhiteSpaceConverter IsNullOrWhiteSpace = new() { True = TrueObject, False = FalseObject };

    /// <summary>
    /// Gets a converter that returns <see langword="true"/> when a value is neither <see langword="null"/> nor
    /// white-space only, and <see langword="false"/> otherwise.
    /// </summary>
    public static readonly NotNullOrWhiteSpaceConverter IsNotNullOrWhiteSpace = new() { True = TrueObject, False = FalseObject };

    /// <summary>
    /// Gets a converter that returns <see langword="true"/> when a value is <see langword="null"/>, and
    /// <see langword="false"/> otherwise.
    /// </summary>
    public static readonly NullConverter IsNull = new() { True = TrueObject, False = FalseObject };

    /// <summary>
    /// Gets a converter that returns <see langword="true"/> when a value is not <see langword="null"/>, and
    /// <see langword="false"/> otherwise.
    /// </summary>
    public static readonly NotNullConverter IsNotNull = new() { True = TrueObject, False = FalseObject };

#if __WPF__
    /// <summary>
    /// Stores a boxed <see cref="Visibility.Visible"/> value used as the visible result by the predefined visibility
    /// converters.
    /// </summary>
    private static readonly object VisibleObject = Visibility.Visible;

    /// <summary>
    /// Stores a boxed <see cref="Visibility.Collapsed"/> value used as the collapsed result by the predefined
    /// visibility converters.
    /// </summary>
    private static readonly object CollapsedObject = Visibility.Collapsed;

    /// <summary>
    /// Gets a converter that maps <see langword="true"/> to <see cref="Visibility.Visible"/> and
    /// <see langword="false"/> to <see cref="Visibility.Collapsed"/>.
    /// </summary>
    public static readonly BooleanConverter BooleanToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that maps <see langword="true"/> to <see cref="Visibility.Collapsed"/> and
    /// <see langword="false"/> to <see cref="Visibility.Visible"/>.
    /// </summary>
    public static readonly BooleanConverter BooleanToVisibilityReverse = new() { True = CollapsedObject, False = VisibleObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when a value is <see langword="null"/> or empty,
    /// and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly NullOrEmptyConverter IsNullOrEmptyToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when a value is not <see langword="null"/> and
    /// not empty, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly NotNullOrEmptyConverter IsNotNullOrEmptyToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when a value is <see langword="null"/>, empty,
    /// or white-space only, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly NullOrWhiteSpaceConverter IsNullOrWhiteSpaceToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when a value is not <see langword="null"/> and
    /// not white-space only, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly NotNullOrWhiteSpaceConverter IsNotNullOrWhiteSpaceToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when a value is <see langword="null"/>, and
    /// <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly NullConverter IsNullToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when a value is not <see langword="null"/>, and
    /// <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly NotNullConverter IsNotNullToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when the binding value equals the configured
    /// <see cref="CompareConverter.Compare"/> value, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly EqualConverter EqualToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when the binding value is greater than the
    /// configured <see cref="CompareConverter.Compare"/> value, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly GreaterThanConverter GreaterThanToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when the binding value is greater than or equal to
    /// the configured <see cref="CompareConverter.Compare"/> value, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly GreaterThanOrEqualConverter GreaterThanOrEqualToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when the binding value is less than the configured
    /// <see cref="CompareConverter.Compare"/> value, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly LessThanConverter LessThanToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when the binding value is less than or equal to
    /// the configured <see cref="CompareConverter.Compare"/> value, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly LessThanOrEqualConverter LessThanOrEqualToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that returns <see cref="Visibility.Visible"/> when the binding value differs from the configured
    /// <see cref="CompareConverter.Compare"/> value, and <see cref="Visibility.Collapsed"/> otherwise.
    /// </summary>
    public static readonly NotEqualConverter NotEqualToVisibility = new() { True = VisibleObject, False = CollapsedObject };

    /// <summary>
    /// Gets a converter that parses a color string, such as <c>Red</c> or <c>#FF8800</c>, into a WPF
    /// <see cref="System.Windows.Media.Color"/>.
    /// </summary>
    public static readonly ColorConverter ColorConverter = new();

    /// <summary>
    /// Gets a converter that parses a brush string, such as <c>Red</c> or <c>#FF8800</c>, into a WPF
    /// <see cref="System.Windows.Media.Brush"/>.
    /// </summary>
    public static readonly BrushConverter BrushConverter = new();
#endif
}
