# PoliteLibrary

Polite provides the following features:

- **Source generators** – `[RelayCommand]`, `[ResourceTypeWrapper]`, `[TypeWrapper]`, and `[TypeMapped]` generate command properties, observable wrappers for static sources, forwarding wrappers, and object mapping classes.
- **WPF support** – `[DependencyProperty]`, `[RoutedEvent]`, and `[ResourceTypeMarkup]` generate boilerplate WPF dependency properties, routed events, and resource markup extensions from partial declarations.
- **Runtime library** – commands, contexts, JSON configuration, pools, and type conversion.

## Source generators

### `[RelayCommand]`

Annotate an instance method in a `partial` class to generate a lazily cached command property.

```csharp
using System.Threading.Tasks;
using Polite;

public partial class ViewModel
{
    [RelayCommand]
    private void Save() { }

    [RelayCommand("LoadCommand", nameof(CanLoad))]
    private Task LoadAsync(string path) => Task.CompletedTask;

    private bool CanLoad(string path) => !string.IsNullOrEmpty(path);
}

// viewModel.SaveCommand.Execute();
// await viewModel.LoadCommand.ExecuteAsync("data.json");
```

- The command name defaults to the method name with a trailing `Async` removed and `Command` appended.
- Methods can return `void`, `Task`, `ValueTask`, `Task<T>`, or `ValueTask<T>` and take zero or one parameter.
- Invalid declarations report `POLITE001`.

### `[ResourceTypeWrapper]`

Wrap a class with static properties to get read-only instance properties, change notification, a keys enum, and a `GetString` helper.

```csharp
using Polite;

public static class AppSettings
{
    public static string Title { get; set; } = "Polite";
    public static int FontSize { get; set; } = 14;
}

[ResourceTypeWrapper(typeof(AppSettings))]
public partial class SettingsView { }

// var view = new SettingsView();
// AppSettings.Title = "Updated";
// view.Refresh();
// string? title = SettingsView.GetString(SettingsViewKeys.Title);
```

- Wrapped properties forward to the source's accessible static properties.
- If the source declares static `ResourceManager` and `Culture`, `Refresh(CultureInfo?)` also updates the culture.
- This attribute does not require `[ResourceTypeMarkup]`; the wrapper is generated independently. When the target also has `[ResourceTypeMarkup]`, the markup generator supplies the `Instance` singleton and markup extension.
- Invalid declarations report `POLITE003`.

### `[TypeWrapper]`

Generate a forwarding wrapper around another class.

```csharp
using Polite;

public class Source
{
    public void Say(string text) { }
}

[TypeWrapper(typeof(Source))]
public partial class SourceView { }

// var view = new SourceView(source);
// view.Say("hello");
```

- Forwards public methods and properties, including static members and indexers.
- Instance methods returning the source type return `this` for chaining.
- Invalid declarations report `POLITE004`.

### `[TypeMapped]`

Generate a mapping partial class for another class. The generated constructor copies public source properties into plain generated properties, and `ToXxx()` writes them back to the private source instance.

```csharp
using System.Collections.Generic;
using Polite;

public class Address
{
    public string City { get; set; } = "";
}

public class Person
{
    public string Name { get; set; } = "";
    public Address Address { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
}

[TypeMapped(typeof(Address))]
public partial class AddressModel { }

[TypeMapped(typeof(Person))]
public partial class PersonModel { }

// var model = new PersonModel(person);
// model.Name = "Updated";
// model.Address.City = "Seattle";
// Person result = model.ToPerson();
```

- Only public source properties are mapped; getters/setters are generated to match whether the source property is readable/writable.
- XML documentation comments and regular comments on mapped source properties are copied to the generated properties.
- The private source field and set-only backing fields carry `DebuggerBrowsable(Never)` and `EditorBrowsable(Never)`.
- Object properties use the `[TypeMapped]` class for their type when one exists; otherwise the original type is used and the value is passed through unchanged.
- Collection, array, and dictionary properties (for example `List<T>`, `IEnumerable<T>`, `HashSet<T>`, `ObservableCollection<T>`, `Collection<T>`, `ReadOnlyCollection<T>`, `ReadOnlyObservableCollection<T>`, `Queue<T>`, `Stack<T>`, `LinkedList<T>`, `ConcurrentBag<T>`, `ImmutableArray<T>`, `ImmutableList<T>`, `Dictionary<TKey, TValue>`, `ReadOnlyDictionary<TKey, TValue>`, and `ImmutableDictionary<TKey, TValue>`) are recreated and populated during mapping; the declared collection type is preserved when it can be constructed, and element/key/value types follow the same mapping rules.
- Read-only collection properties (no public setter) are written back by `ToXxx()` by clearing the source collection and adding the mapped items when the collection supports clearing and adding (for example `List<T>`, `HashSet<T>`, `ObservableCollection<T>`, `Queue<T>`, `Stack<T>`, `LinkedList<T>`, `Dictionary<TKey, TValue>`, and mutable collection interfaces). Collection types that cannot be cleared and populated (arrays, `ReadOnlyCollection<T>`, `ReadOnlyObservableCollection<T>`, `IReadOnlyList<T>`, `ImmutableList<T>`, `ReadOnlyDictionary<TKey, TValue>`, `ImmutableDictionary<TKey, TValue>`, and so on) are treated as read-only collections and are not written back.
- `ToXxx()` is named after the mapped source type and returns the private source instance.
- Invalid declarations report `POLITE005`.

## WPF support

### `[DependencyProperty]`

```csharp
using System.Windows;
using Polite.Wpf;

public partial class GeneratedControl : UIElement
{
    [DependencyProperty(5, nameof(OnCountChanged))]
    public partial int Count { get; set; }

    [DependencyProperty(IsReadOnly = true)]
    public partial int State { get; private set; }

    private static void OnCountChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) { }
}
```

- Supports default values, change/coerce callbacks, `FrameworkPropertyMetadataOptions`, `UpdateSourceTrigger`, and read-only properties.
- Invalid declarations report `POLITE003`.

### `[RoutedEvent]`

```csharp
using System.Windows;
using Polite.Wpf;

public partial class GeneratedControl : UIElement
{
    [RoutedEvent]
    public partial event RoutedEventHandler? Activated;
}
```

- The event is registered and wired to `AddHandler`/`RemoveHandler`.
- Invalid declarations report `POLITE001`.

### `[ResourceTypeMarkup]`

Generate a WPF markup extension that binds to a resource wrapper's `Instance` singleton, or to a standalone resource type when `[ResourceTypeWrapper]` is not applied.

```csharp
using Polite;
using Polite.Wpf;

public static class AppStrings
{
    public static string Greeting => "Hello";
}

[ResourceTypeWrapper(typeof(AppStrings))]
[ResourceTypeMarkup]
public partial class AppStringsView { }

// <TextBlock Text="{wpf:AppStringsView Key=Greeting}" />
// var extension = new AppStringsViewExtension(AppStringsViewKeys.Greeting);
```

- The target must be a non-static partial class. `[ResourceTypeWrapper]` is optional: when it is absent, the markup generator emits `<Target>Keys` (using `MarkupType`'s static properties as keys when specified) and `public static <Target> Instance` when no accessible static `Instance` exists.
- Generates a sealed `<ClassName>Extension` markup extension in the same namespace that holds a single `Binding` with `Source = <Target>.Instance`. The `Key` property typed as `<ClassName>Keys` updates the binding path through the C# `field` keyword, and `ProvideValue` returns `binding.ProvideValue(serviceProvider)`.
- Emits assembly-level `[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "<namespace>")]` and `[assembly: XmlnsPrefix("<namespace>", "polite")]` attributes for the `MarkupType` namespace (or the target namespace when `MarkupType` is omitted). Each namespace is registered only once, even when multiple targets share it.
- Invalid declarations report `POLITE002`.

### Fluent extensions (`Fluent.With<T>`)

```csharp
using System.Windows;
using System.Windows.Controls;
using Polite.Wpf;

// var window = Fluent.With<Window>()
//     .Title("Polite")
//     .Left(10)
//     .Content("Body")
//     .Width(320);
//
// var button = Fluent.With(new Button()).IsDefault(true).Content("Click");
// button.OnClick((sender, args) => { });
```

- Generates one extension class only for each type used with `Fluent.With<T>()` or `Fluent.With<T>(T)` (including the type inferred from the argument) and for every class in its base chain, for example `Button` → `ButtonBase` → `ContentControl` → `Control` → `FrameworkElement` → `UIElement`. Types that are not used are not generated.
- `internalGeneration` defaults to `true` and generates `public static class _<TypeName>PublicExtension`; pass `internalGeneration: false` to generate `internal static class _<TypeName>InternalExtension`.
- Every public writable property becomes a method that assigns the value and returns the same instance, and every public event becomes an `On<EventName>` method that subscribes the handler and returns the same instance.
- Read-only, `init`-only, static, indexer, explicit interface, and inaccessible members are skipped, as are `[Experimental]` and `[Obsolete]` types and members.
- Generic types are skipped, and an extension class that already exists in source is not generated again.
- Generation only runs when `Polite.Wpf.Fluent` is available and the compilation calls `Fluent.With`.

### Converters

`Polite.Wpf` provides reusable `IValueConverter` implementations, a static `Converters` class with ready-to-use presets, and markup extensions for inline converter configuration.

```xml
<Window xmlns:polite="clr-namespace:Polite.Wpf;assembly=Polite.Wpf">
    <Window.Resources>
        <!-- Static preset from Converters. -->
        <TextBlock Text="{Binding Name}"
                   Visibility="{Binding HasName,
                       Converter={x:Static polite:Converters.BooleanToVisibility}}" />

        <!-- Inline converter configured through its markup extension. -->
        <TextBlock Text="{Binding Count,
                       Converter={polite:EqualConverter Input=0,
                           True={x:Static Visibility.Collapsed},
                           False={x:Static Visibility.Visible}}}" />

        <!-- Stateful converters configured as resources. -->
        <polite:If x:Key="IfConverter" True="Yes" False="No" />

        <polite:Switch x:Key="SwitchConverter" DefaultValue="Unknown">
            <polite:Switch.Cases>
                <polite:Case Input="1" Value="One" />
                <polite:Case Input="2" Value="Two" />
            </polite:Switch.Cases>
        </polite:Switch>
    </Window.Resources>
</Window>
```

- Use `{x:Static polite:Converters.<Name>}` for presets such as `BooleanToVisibility`, `BooleanToVisibilityReverse`, `BooleanReverse`, `IsNull`, `IsNotNull`, `IsNullOrEmpty`, `IsNotNullOrEmpty`, `IsNullOrWhiteSpace`, `IsNotNullOrWhiteSpace`, their `...ToVisibility` variants, the comparison `...ToVisibility` variants (`EqualToVisibility`, `GreaterThanToVisibility`, etc.), `GetEnumDescription`, `GetEnumDisplayName`, `StringToColor`, `StringToBrush`, and `GetLength`.
- Use inline markup extensions such as `{polite:EqualConverter}`, `{polite:NotEqualConverter}`, `{polite:GreaterThanConverter}`, `{polite:LessThanConverter}`, `{polite:ColorConverter}`, and `{polite:BrushConverter}` to create configured converter instances.
- `If` selects `True` or `False` for a boolean input; `Switch` maps matching `Case.Input` values to `Case.Value` and falls back to `DefaultValue`.
- `RangeConverter` and `OutOfRangeConverter` test numeric values using `MinValue`, `MaxValue`, and `IncludeEquals`. `CollectionCountConverter` returns the count of an `IEnumerable`. `EnumDescriptionConverter` and `EnumDisplayNameConverter` read `[Description]` and `[DisplayName]` metadata.
- `CompositeConverter` chains multiple converters in order; `FuncConverter` wraps delegates; `DebugConverter` and `PrintConverter` trace values while passing them through unchanged.

## Runtime library

### Commands

```csharp
using System.Threading.Tasks;
using Polite;

IRelayCommand command = new RelayCommand(() => Console.WriteLine("Run"), () => true);
command.Execute();

IRelayCommandAsync<string> asyncCommand = new RelayCommandAsync<string>(
    async value => await Task.Delay(value.Length),
    value => value.Length > 0);
await asyncCommand.ExecuteAsync("data");

RelayCommand.SetGlobalCommandExceptionCallback(ex => Console.WriteLine(ex.Message));
```

- `IRelayCommand`/`IRelayCommandAsync` expose `CanExecute()`, `Execute()`/`ExecuteAsync()`, and `IsExecuting`.
- Generic variants pass one parameter.
- `RelayCommand`/`RelayCommandAsync` accept optional `canExecute` predicates.

### Contexts

```csharp
using Polite;

var context = new Context();
context.SetValue("userId", 42);
int id = context.GetValue<int>("userId");
bool found = context.TryGetValue("userId", out int value);
```

- `IContext` stores typed values by type and optional key; missing values throw `InvalidOperationException`.
- `Context` is the general-purpose implementation; `ApplicationContext` is application-scoped.

### Configuration

```csharp
using Polite;

IConfiguration config = ConfigurationFactory.GetConfiguration("configs/app.json", autoMonitor: true);
int port = config.Read("server.port", 8080);
config.Write("server.port", 9090);
```

- Reads dot-separated JSON paths and converts values to the requested type.
- `Read(key, defaultValue)` writes the default when the key is missing.
- `autoMonitor: true` reloads the file when it changes; `Reload()` forces a reload.

### Pools

```csharp
using Polite;

byte[] array = SimpleArrayPool<byte>.Shared.Rent(100);
SimpleArrayPool<byte>.Shared.Return(array);

SimpleObjectPool<MyBuffer>.Register<MyBuffer>();
MyBuffer buffer = SimpleObjectPool<MyBuffer>.Shared.Rent();
SimpleObjectPool<MyBuffer>.Shared.Return(buffer);
```

- `SimpleArrayPool<T>.Shared` rents and returns power-of-two arrays with thread-local caching.
- `SimpleObjectPool<T>` pools objects registered through `Register(IPooledObjectPolicy<T>)` or `Register<Target>()`; `IResettable` objects are reset on return.

### Type conversion

```csharp
using Polite;

int number = "42".Typed().To<int>();
Console.WriteLine(number.Typed().To<string>());

TypeConverterExtensions.ConvertRegister<Version, string>(v => v.ToString());
string text = new Version(1, 2).Typed().To<string>();
```

- `value.Typed().To<T>()` converts between built-in types, enums, and strings.
- `ConvertRegister` adds custom converters.
- Unsupported or invalid conversions throw `InvalidCastException`.

## Diagnostics

| ID | Generator | Severity | Message |
| --- | --- | --- | --- |
| `POLITE001` | `RelayCommandGenerator` | Error | Cannot generate binding command |
| `POLITE002` | `ResourceTypeMarkupGenerator` | Error | Cannot generate resource type markup extension |
| `POLITE003` | `ResourceTypeWrapperGenerator` | Error | Cannot generate resource type wrapper |
| `POLITE004` | `TypeWrapperGenerator` | Error | Cannot generate type wrapper |
| `POLITE005` | `TypeMappedGenerator` | Error | Cannot generate type mapping |
| `POLITE001` | `RoutedEventGenerator` | Error | Invalid routed event declaration |
| `POLITE003` | `DependencyPropertyGenerator` | Error | Invalid dependency property declaration |
