namespace Polite;

/// <summary>
/// Causes an observable wrapper to be generated around the accessible static properties of another type.
/// </summary>
/// <remarks>
/// <para>
/// Place this attribute on a non-static partial class; that class and every enclosing type must also be
/// partial and not file-local. For every accessible, readable static property declared on
/// <see cref="WrapperType"/>, the generator emits a read-only instance property with matching name and type.
/// Each generated getter reads the source property's current value. Static fields and inherited properties
/// are excluded.
/// </para>
/// <para>
/// The generated class implements <see cref="System.ComponentModel.INotifyPropertyChanged"/>. Its
/// parameterless <c>Refresh()</c> method raises an individual change notification for every generated
/// property using cached event arguments. Changes on the source type are not tracked automatically, so
/// callers invoke <c>Refresh()</c> whenever bound values should be refreshed.
/// </para>
/// <para>
/// When the source type exposes both a static <c>ResourceManager</c> member of type
/// <see cref="System.Resources.ResourceManager"/> and a static <c>Culture</c> member of type
/// <see cref="System.Globalization.CultureInfo"/>, whether field or property, it is recognized as a resource
/// class. Those two members are left unwrapped and excluded from the generated enum. In that case the generator emits
/// <c>Refresh(CultureInfo? Culture)</c> instead of the parameterless overload; it assigns the accessible,
/// writable source <c>Culture</c> member and then notifies all wrapped properties. A
/// <see langword="null"/> argument assigns <see langword="null"/> to that source member.
/// </para>
/// <para>
/// The generator also emits a public enum in the annotated class's namespace whose name is the annotated
/// class name followed by <c>Keys</c>. Its members cover every static property declared by the source,
/// including inaccessible properties, except the resource <c>ResourceManager</c> and <c>Culture</c> members
/// of a resource class. Available source property comments
/// and XML documentation are copied to the generated wrapper properties and enum members.
/// </para>
/// <para>
/// The generated static <c>GetString</c> method accepts that enum and returns the current value of an
/// accessible readable string property. For other properties it throws <see cref="InvalidOperationException"/>,
/// and for an unknown enum value it throws <see cref="ArgumentOutOfRangeException"/>. Each annotated class
/// receives its own enum, and duplicate class names in one namespace trigger a <c>POLITE003</c> diagnostic.
/// </para>
/// <para>
/// This attribute works independently of <c>Polite.Wpf.ResourceTypeMarkupAttribute</c> and does not require
/// markup extensions. If the target also carries <c>Polite.Wpf.ResourceTypeMarkupAttribute</c>, the markup
/// generator supplies the markup extension and, when needed, the binding source singleton (<c>Instance</c>).
/// </para>
/// <para>
/// Invalid source or target declarations, inaccessible property types, and conflicting member names all
/// result in a <c>POLITE003</c> generator diagnostic.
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
    /// <summary>Creates the attribute for a source type whose static properties should be wrapped.</summary>
    /// <param name="wrapperType">An accessible, non-generic class that declares the static properties to expose.</param>
    public ResourceTypeWrapperAttribute(Type wrapperType)
    {
        WrapperType = wrapperType ?? throw new ArgumentNullException(nameof(wrapperType));
    }

    /// <summary>Gets the source type whose accessible static properties are exposed by the generated wrapper.</summary>
    public Type WrapperType { get; }
}
