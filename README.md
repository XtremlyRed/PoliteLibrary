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

Apply `[ResourceTypeEnveloper]` to a non-static partial class to expose the accessible, readable static properties declared by another class as read-only instance properties. The generated class implements `INotifyPropertyChanged` and uses cached event arguments.

```csharp
using Polite;

public static class AppSettings
{
    public static string Title { get; set; } = "Polite";
    public static int FontSize { get; set; } = 14;
}

[ResourceTypeEnveloper(typeof(AppSettings))]
public partial class SettingsView { }

// var view = new SettingsView();
// AppSettings.Title = "Updated";
// view.Refresh();
// string? title = SettingsView.GetString(SettingsViewKeys.Title);
```

`Refresh()` raises a notification for every wrapped property; it does not subscribe to source changes. Static fields are not wrapped. If the source declares static `ResourceManager` and `Culture` fields or properties of types `System.Resources.ResourceManager` and `System.Globalization.CultureInfo`, those members are excluded from wrapping and `Refresh(CultureInfo? Culture)` first assigns the writable `Culture` member, then raises notifications.

The generator also adds a public enum named after the annotated class with a `Keys` suffix in the wrapper's namespace, containing every declared static property (including private and resource metadata properties). Each annotated class gets its own enum, even when multiple wrappers use the same source; two annotated classes with the same name in the same namespace, or an existing type with that enum name, produce a `POLITE003` diagnostic. The static `GetString` method returns the current value of an accessible readable string property; it throws `InvalidOperationException` for non-string, inaccessible, or unreadable properties and `ArgumentOutOfRangeException` for unknown keys. Source comments and XML documentation are copied to the generated wrapper properties and enum members. Invalid declarations, inaccessible return types, conflicting enum names and member conflicts produce `POLITE003` diagnostics.

When referencing `Polite` as a project, each consuming project must also reference `Polite.Generator` as an analyzer; analyzer project references are not transitive. For example, add `<ProjectReference Include="..\Polite.Generator\Polite.Generator.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />` using the correct relative path. The Polite NuGet package includes the analyzer.

This repository enables `EmitCompilerGeneratedFiles`, so a build writes generated sources under each project's `obj\<configuration>\<target framework>\generated` directory. Resource wrapper files are named after the target class, for example `SettingsView.g.cs`; targets with the same class name use separate subdirectories. The compiler also writes output from other generators there. For consuming projects outside this repository, set `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` in the project file to enable the same output; `CompilerGeneratedFilesOutputPath` can override the default directory.
