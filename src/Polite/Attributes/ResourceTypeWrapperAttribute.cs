namespace Polite;

/// <summary>
/// Generates an observable instance wrapper for the accessible static properties of another class.
/// </summary>
/// <remarks>
/// <para>
/// Apply this attribute to a non-static partial class. The class and any enclosing types must be
/// non-file-local partial classes. The generator adds a read-only instance property with the same
/// name and type for each accessible, readable static property declared by <see cref="WrapperType"/>.
/// Each getter reads the current value from the source class. Static fields and inherited properties
/// are not wrapped.
/// </para>
/// <para>
/// The generated class implements <see cref="System.ComponentModel.INotifyPropertyChanged"/>.
/// Its parameterless <c>Refresh()</c> method raises a separate notification for each generated
/// property, using cached event arguments. Source changes are not observed automatically; callers
/// must invoke <c>Refresh()</c> when bindings need to be updated.
/// </para>
/// <para>
/// If the source declares both a static <c>ResourceManager</c> member of type
/// <see cref="System.Resources.ResourceManager"/> and a static <c>Culture</c> member of type
/// <see cref="System.Globalization.CultureInfo"/>, each as a field or property, it is treated as a
/// resource class. Those two members are not wrapped. Instead of the parameterless method, the
/// generator creates <c>Refresh(CultureInfo? Culture)</c>, which assigns the accessible, writable
/// source <c>Culture</c> member before notifying all wrapped properties. Passing <see langword="null"/>
/// assigns <see langword="null"/> to the source member.
/// </para>
/// <para>
/// The generator also declares a public enum in the annotated class's namespace, named after
/// the annotated class with a <c>Keys</c> suffix. Its members represent all static properties
/// declared by the source, including inaccessible properties and resource metadata properties.
/// Source property comments and XML documentation are copied to the corresponding generated
/// wrapper properties and enum members when available.
/// </para>
/// <para>
/// The generated static <c>GetString</c> method accepts this enum and returns the current value
/// of an accessible readable string property. It throws <see cref="InvalidOperationException"/>
/// for other properties and <see cref="ArgumentOutOfRangeException"/> for an unknown enum value.
/// Each annotated class gets its own enum; classes with the same name in the same namespace
/// produce a <c>POLITE003</c> diagnostic.
/// </para>
/// <para>
/// When the annotated class also has <c>Polite.Wpf.ResourceTypeMarkupAttribute</c>, the generator
/// adds a public static <c>Instance</c> property initialized with the target type's parameterless
/// constructor, unless the target already declares an accessible static <c>Instance</c> member.
/// The markup extension uses this property as its binding source.
/// </para>
/// <para>
/// Invalid source or target declarations, inaccessible property types, and member name conflicts
/// produce a <c>POLITE003</c> generator diagnostic.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public static class Settings
/// {
///     public static string Title { get; set; } = "Initial";
/// }
///
/// [ResourceTypeWrapper(typeof(Settings))]
/// public partial class SettingsView { }
///
/// // var view = new SettingsView();
/// // Settings.Title = "Updated";
/// // view.Refresh();
/// // string? title = SettingsView.GetString(SettingsViewKeys.Title);
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public class ResourceTypeWrapperAttribute : Attribute
{
    /// <summary>Specifies the class whose static properties are exposed by the generated wrapper.</summary>
    /// <param name="wrapperType">An accessible, closed class type containing the static properties to wrap.</param>
    public ResourceTypeWrapperAttribute(Type wrapperType)
    {
        WrapperType = wrapperType ?? throw new ArgumentNullException(nameof(wrapperType));
    }

    /// <summary>Gets the source class whose static properties are exposed by the generated wrapper.</summary>
    public Type WrapperType { get; }
}
