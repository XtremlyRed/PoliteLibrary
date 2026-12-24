using System.Windows;

namespace Polite.Wpf;

/// <summary>Requests a WPF dependency property implementation for a partial property.</summary>
/// <remarks>
/// The annotated property and every enclosing type must be partial. The containing type must derive from
/// <see cref="DependencyObject"/>. Writable properties require both <c>get</c> and <c>set</c> accessors;
/// getter-only properties, or properties with <see cref="IsReadOnly"/> set to <see langword="true"/>,
/// are registered as read-only properties.
/// The source generator creates the public <c>DependencyProperty</c> identifier, a private
/// <c>DependencyPropertyKey</c> when required, and property accessors backed by the WPF property system.
/// </remarks>
[AttributeUsage(AttributeTargets.Property)]
public class DependencyPropertyAttribute : Attribute
{
    /// <summary>Initializes the attribute with no default value, callbacks, or additional metadata.</summary>
    public DependencyPropertyAttribute() { }

    /// <summary>Initializes the attribute with a metadata default value.</summary>
    /// <param name="defaultValue">
    /// A value allowed in an attribute argument, or a C# expression string when
    /// <see cref="IsDefaultValueExpression"/> is set to <see langword="true"/>. Pass <see langword="null"/>
    /// to use the property's type default value.
    /// </param>
    public DependencyPropertyAttribute(object? defaultValue)
    {
        DefaultValue = defaultValue;
    }

    /// <summary>Initializes the attribute with a metadata default value and a property-changed callback.</summary>
    /// <param name="defaultValue">The metadata default value; see <see cref="DefaultValue"/>.</param>
    /// <param name="propertyChangedCallbackMethodName">
    /// The name of a static method compatible with <see cref="PropertyChangedCallback"/>.
    /// </param>
    public DependencyPropertyAttribute(object? defaultValue, string propertyChangedCallbackMethodName)
    {
        DefaultValue = defaultValue;
        PropertyChangedCallbackMethodName = propertyChangedCallbackMethodName;
    }

    /// <summary>Initializes the attribute with a default value and both metadata callbacks.</summary>
    /// <param name="defaultValue">The metadata default value; see <see cref="DefaultValue"/>.</param>
    /// <param name="propertyChangedCallbackMethodName">
    /// The name of a static method compatible with <see cref="PropertyChangedCallback"/>.
    /// </param>
    /// <param name="coerceValueCallbackMethodName">
    /// The name of a static method compatible with <see cref="CoerceValueCallback"/>.
    /// </param>
    public DependencyPropertyAttribute(object? defaultValue, string propertyChangedCallbackMethodName, string coerceValueCallbackMethodName)
    {
        DefaultValue = defaultValue;
        PropertyChangedCallbackMethodName = propertyChangedCallbackMethodName;
        CoerceValueCallbackMethodName = coerceValueCallbackMethodName;
    }

    /// <summary>
    /// Gets or initializes whether the dependency property is registered with
    /// <see cref="System.Windows.DependencyProperty.RegisterReadOnly"/>. Getter-only properties are treated as read-only
    /// automatically. A private setter is allowed on a read-only property and writes through its property key.
    /// </summary>
    public bool IsReadOnly { get; init; }

    /// <summary>
    /// <para>
    /// Gets or initializes whether <see cref="DefaultValue"/> contains C# source text instead of an attribute
    /// constant. The expression must be trusted source text and produce the annotated property's type.
    /// </para>
    /// <para>
    /// Usage: <c>[DependencyProperty("new Thickness(5, 5, 5, 5)", IsDefaultValueExpression = true)]</c>
    /// </para>
    /// </summary>
    public bool IsDefaultValueExpression { get; init; }

    /// <summary>
    /// Gets or initializes the value passed to <see cref="FrameworkPropertyMetadata"/> as the dependency
    /// property's default. A <see langword="null"/> value selects the property's type default. When
    /// <see cref="IsDefaultValueExpression"/> is <see langword="true"/>, this value must be a valid C# expression
    /// string and is inserted directly into the generated source.
    /// </summary>
    public object? DefaultValue { get; init; }

    /// <summary>
    /// Gets or initializes the name of a static method compatible with <see cref="PropertyChangedCallback"/>.
    /// A <see langword="null"/> or unspecified value disables the property-changed callback.
    /// </summary>
    public string? PropertyChangedCallbackMethodName { get; init; }

    /// <summary>
    /// Gets or initializes the name of a static method compatible with <see cref="CoerceValueCallback"/>.
    /// A <see langword="null"/> or unspecified value disables the coercion callback.
    /// </summary>
    public string? CoerceValueCallbackMethodName { get; init; }

    /// <summary>
    /// Gets or initializes the <see cref="FrameworkPropertyMetadataOptions"/> passed to the generated WPF
    /// property metadata.
    /// </summary>
    public FrameworkPropertyMetadataOptions MetadataOptions { get; init; }

    /// <summary>
    /// Gets or initializes the default binding update trigger. <see cref="UpdateSourceTrigger.Default"/>
    /// preserves the standard WPF framework-property metadata behavior.
    /// </summary>
    public UpdateSourceTrigger UpdateSourceTrigger { get; init; }

    private sealed class ReusablePropertyChangedEventArgs : PropertyChangedEventArgs
    {
        private string propertyName;

        public ReusablePropertyChangedEventArgs()
            : base("NULL") { }

        public override string PropertyName => propertyName;

        public PropertyChangedEventArgs Update(string propertyName)
        {
            this.propertyName = propertyName;
            return this;
        }
    }
}
