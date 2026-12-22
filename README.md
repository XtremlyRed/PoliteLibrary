# PoliteLibrary
polite library

## Type decorators

Apply `[TypeDecorator]` to a partial class or partial interface to generate a decorator for a source class. The `TypeDecoratorGenerator` generates forwarding methods and properties:

```csharp
using Polite;

public class Source
{
    public void Say(string text) { }
}

[TypeDecorator(typeof(Source))]
public partial class DirectSourceView { }

[TypeDecorator(typeof(Source))]
public partial interface ISourceView { }

// var view = new DirectSourceView(source);
// ISourceView other = new SourceView(source);
// other.Say("hello");
```

The `functionDecorator` constructor argument controls method forwarding for both classes and interfaces and defaults to `true`. For example, `[TypeDecorator(typeof(Source), functionDecorator: false)]` disables forwarded methods while retaining property forwarding and the generated constructor. The second positional argument now specifies `functionDecorator`, not `canConvertBack`; update existing positional uses to `canConvertBack: true` when conversion is intended.

Set the constructor argument `canConvertBack` to `true` on a class, for example `[TypeDecorator(typeof(Source), canConvertBack: true)]`, to generate `ToDirectSourceView()`. It returns the retained `Source` instance directly, without copying. The method name is `To` followed by the decorated class name. This option is independent of `functionDecorator` and is ignored on interfaces and their generated implementations. If another constructor leaves the retained source uninitialized, the method returns null at runtime.

The constructor retains the non-null source instance, and generated methods forward calls and arguments to it. An instance method returning the source type invokes the source method, discards its return value, and returns the current decorator class or interface for chaining. This applies even when the source returns null or a different instance. For a static source method returning the source type, a non-null result is wrapped in a new decorator and null remains null. Nullable return annotations are preserved. Other return types are forwarded unchanged. Methods whose source-type returns cannot be wrapped are skipped, including by-reference returns and static returns on abstract decorators or decorators with required members. Public methods from base classes are included; methods inherited from `System.Object`, constructors, property accessors, and operators are not included. Static source methods are forwarded through their declaring type. Overloads, generic method constraints, optional and `params` arguments, `ref`/`in`/`out` parameters, and other by-reference returns are preserved. Source class and method comments and XML documentation are copied to the decorator, interface and generated implementation when available. Existing XML documentation on a partial class or interface takes precedence over source class documentation.

Properties with public getters and/or setters are forwarded directly to the retained source, including read/write, read-only, write-only, static properties, and indexers. Generated decorator properties are always public instance properties; a static source property is accessed through its declaring type. Init-only setters are not forwarded: a property with a public getter remains read-only, while an init-only-only property is skipped. Properties hiding inherited properties use normal C# name hiding, and properties with unsafe types are skipped. Source property comments and XML documentation are copied where available; forwarded properties carry `GeneratedCodeAttribute`.

The annotated declaration must be a non-static, non-record, non-file-local partial class or partial interface, and enclosing types must also be partial. An interface name must start with `I` and contain at least one more character; its implementation name removes that initial `I`. The generated implementation is a sealed partial class and can be extended by a matching partial class declaration. The interface must not already declare or inherit members. Existing class members cannot conflict with generated members or the source constructor. The private source field is named from the source type in camel case, with a numeric suffix if needed to avoid conflicts. Forwarded members do not check whether the source is null, so any existing constructor must initialize it. Methods and properties with pointer or function-pointer signatures, and methods with vararg or `ref readonly` parameters, are silently omitted regardless of `AllowUnsafeBlocks`. Invalid declarations produce `POLITE004` diagnostics. The generated private source field is hidden from debugger and editor browsing, and generated members carry `GeneratedCodeAttribute`.

## Generated relay commands

Annotate an instance method in a `partial` class with `[RelayCommand]` to generate a lazily cached public command property. Every enclosing type must also be partial and cannot be file-local. The default name removes a trailing `Async`, then adds `Command` unless it already ends in `Command`. All valid commands declared in the same type are emitted into one generated file, including commands from separate partial declarations.

```csharp
using System.Threading.Tasks;
using Polite;

public partial class ViewModel
{
    [RelayCommand("SaveCommand", nameof(CanSave))]
    private Task SaveAsync(string? value) => Task.CompletedTask;

    private bool CanSave(string? value) => value is not null;

    [RelayCommand]
    private void Reset() { }
}
```

The generator emits both commands into one file. The generated partial class is equivalent to the following (attributes and fully qualified names are omitted for clarity):

```csharp
partial class ViewModel
{
    private IRelayCommandAsync<string?>? __RelayCommand_SaveCommand;

    public IRelayCommandAsync<string?> SaveCommand => __RelayCommand_SaveCommand ??=
        new RelayCommandAsync<string?>(
            async __parameter =>
            {
                await this.SaveAsync(__parameter);
            },
            this.CanSave);

    private IRelayCommand? __RelayCommand_ResetCommand;

    public IRelayCommand ResetCommand => __RelayCommand_ResetCommand ??=
        new RelayCommand(this.Reset);
}
```

Methods may take zero or one by-value parameter and return `void`, `Task`, `ValueTask`, `Task<T>`, or `ValueTask<T>`; `async void` is not supported. An optional predicate must be an instance method declared on the same class, return `bool` by value, and accept the same parameter type. The property implements `IRelayCommand` or `IRelayCommandAsync`, with the corresponding type parameter when present. Invalid declarations and name conflicts produce a `POLITE001` diagnostic. The generic parameter type must be valid and sufficiently accessible for the generated public property.

## Observable static sources

Use `[StaticTypeAdapter]` to create a bindable view of an accessible static class or strongly typed resource class. The annotated class must be a non-static, non-abstract, non-generic, top-level `partial` class with a parameterless constructor.

For example:

```csharp
using Polite;

namespace Demo;

public static class AppSettings
{
    /// <summary>The application title.</summary>
    public static string Title { get; set; } = "Polite";
    public static int FontSize { get; set; } = 14;
}

[StaticTypeAdapter(typeof(AppSettings))]
internal partial class SettingsView { }
```

The generator adds the following code in the same namespace (generated-code attributes and fully qualified names are omitted for clarity):

```csharp
public enum SettingsViewKeys
{
    /// <summary>The application title.</summary>
    Title,
    FontSize,
}

partial class SettingsView : System.ComponentModel.INotifyPropertyChanged
{
    private static class __PropertyChangedEventArgs
    {
        public static System.ComponentModel.PropertyChangedEventArgs Title { get; } =
            new System.ComponentModel.PropertyChangedEventArgs(nameof(SettingsView.Title));
        public static System.ComponentModel.PropertyChangedEventArgs FontSize { get; } =
            new System.ComponentModel.PropertyChangedEventArgs(nameof(SettingsView.FontSize));
    }

    public static SettingsView Instance { get; } = new SettingsView();
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public void Refresh()
    {
        PropertyChanged?.Invoke(this, __PropertyChangedEventArgs.Title);
        PropertyChanged?.Invoke(this, __PropertyChangedEventArgs.FontSize);
    }

    public static string? GetString(SettingsViewKeys item)
    {
        return item switch
        {
            SettingsViewKeys.Title => AppSettings.Title,
            SettingsViewKeys.FontSize => throw new System.InvalidOperationException("The selected resource is not a string."),
            _ => throw new System.ArgumentOutOfRangeException(nameof(item), item, "Unknown resource item."),
        };
    }

    /// <summary>The application title.</summary>
    public string Title => AppSettings.Title;
    public int FontSize => AppSettings.FontSize;
}
```

Use `SettingsView.Instance` as the binding source and `SettingsView.GetString(SettingsViewKeys.Title)` to retrieve string values. Accessible static fields and readable properties become read-only properties; their types must be publicly accessible. Available XML documentation is copied to the corresponding properties and enum members.

Strongly typed `.resx` classes marked with `GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", ...)` retain `Culture` and `Refresh(CultureInfo? culture)`, which sets the culture and raises change notifications. For other static classes, call parameterless `Refresh()` after changing source values to notify bindings for every generated property; changes are not observed automatically. `GetString` returns string-valued members, throws for other types, and rejects unknown enum values. Invalid declarations and name conflicts produce `POLITE002` diagnostics. 
