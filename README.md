# PoliteLibrary

Polite provides the following features:

- **Source generators** – `[RelayCommand]`, `[ResourceTypeWrapper]`, and `[TypeWrapper]` generate command properties, observable wrappers for static sources, and forwarding wrappers for classes.
- **WPF support** – `[DependencyProperty]` and `[RoutedEvent]` generate boilerplate WPF dependency properties and routed events from partial declarations.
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

### `[LocationResource]`

Assembly-level attribute describing resource generation (`ResourceType`, `GeneratedNamespace`, `TypeHeader`); currently metadata only.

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
| `POLITE003` | `ResourceTypeWrapperGenerator` | Error | Cannot generate resource type wrapper |
| `POLITE004` | `TypeWrapperGenerator` | Error | Cannot generate type wrapper |
| `POLITE001` | `RoutedEventGenerator` | Error | Invalid routed event declaration |
| `POLITE003` | `DependencyPropertyGenerator` | Error | Invalid dependency property declaration |
