# PoliteLibrary

PoliteLibrary is a .NET runtime library and Roslyn source generator suite. It provides infrastructure primitives for modern .NET applications and a companion package for WPF development. The API is designed to remove repetitive boilerplate while keeping generated code predictable and debuggable.

## Contents

- [Overview](#overview)
- [Packages and requirements](#packages-and-requirements)
- [Installation](#installation)
- [Source generators](#source-generators)
  - [RelayCommand](#relaycommand)
  - [ResourceTypeWrapper](#resourcetypewrapper)
  - [TypeWrapper](#typewrapper)
  - [TypeMapper](#typemapper)
  - [Fluent extensions](#fluent-extensions)
  - [DependencyProperty](#dependencyproperty)
  - [RoutedEvent](#routedevent)
  - [ResourceTypeMarkup](#resourcetypemarkup)
- [WPF runtime](#wpf-runtime)
  - [Converters](#converters)
  - [Markup extensions](#markup-extensions)
  - [Controls and binding helpers](#controls-and-binding-helpers)
- [Runtime library](#runtime-library)
  - [Commands](#commands)
  - [Contexts](#contexts)
  - [Configuration](#configuration)
  - [Logging](#logging)
  - [Events](#events)
  - [Activities](#activities)
  - [Pools](#pools)
  - [Type conversion](#type-conversion)
  - [Utilities and extensions](#utilities-and-extensions)
- [Diagnostics](#diagnostics)
- [License](#license)

## Overview

The repository contains two NuGet packages:

| Package | Contents |
| --- | --- |
| `Polite` | Commands, contexts, event manager, type conversion, fluent extension methods, utility primitives, and the runtime source generators. |
| `Polite.Wpf` | WPF value converters, markup extensions, controls, binding helpers, and the WPF source generators. |

Both packages ship their Roslyn analyzers as part of the NuGet package. No additional analyzer package reference is required.

## Packages and requirements

### Target frameworks

| Package | Target frameworks |
| --- | --- |
| `Polite` | `netstandard2.0`, `net6.0`, `net8.0`, `net10.0`, `net11.0` |
| `Polite.Wpf` | `net462`, `net472`, `net48`, `netcoreapp3.1`, `net6.0-windows`, `net8.0-windows`, `net10.0-windows`, `net11.0-windows` |

The source generators are compiled for `netstandard2.0` and run in the compiler process.

### Compiler support

Generated code uses current C# language features, including the `field` keyword in generated markup extensions. Use a C# 14 capable compiler when building projects that consume the generators. The repository is configured with `LangVersion` 14 and nullable reference types enabled.

## Installation

Install the runtime package:

```shell
dotnet add package Polite
```

Install the WPF package when building a WPF application:

```shell
dotnet add package Polite.Wpf
```

## Source generators

The runtime generators are included with `Polite`; the WPF generators are included with `Polite.Wpf`. Annotated classes must be declared `partial`, including every enclosing type. Invalid declarations produce compiler diagnostics listed in the [Diagnostics](#diagnostics) section.

### RelayCommand

`[RelayCommand]` generates a lazily cached command property for an instance method.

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

- The generated property name defaults to the method name with a trailing `Async` removed and `Command` appended.
- Methods may return `void`, `Task`, `ValueTask`, `Task<T>`, or `ValueTask<T>` and accept zero or one parameter.
- The optional `canExecute` method name supplies the command's eligibility predicate.
- The generated property is created lazily and cached for the lifetime of the containing instance.

### ResourceTypeWrapper

`[ResourceTypeWrapper]` generates an observable wrapper around the accessible static properties of another type.

```csharp
using System.Globalization;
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

- Generated read-only instance properties read the current values of the source's accessible static properties. Static fields and inherited properties are excluded.
- The generated class implements `INotifyPropertyChanged`. Call `Refresh()` to raise change notifications after the source values change.
- A `<WrapperName>Keys` enum is generated for the source's static properties, and `GetString(keys)` returns the current value of an accessible string property. `GetString` throws `InvalidOperationException` when the key maps to a non-string or inaccessible property, and `ArgumentOutOfRangeException` for unknown keys.
- When the source exposes static `ResourceManager` and `Culture` members, those two members are excluded from the wrapper and the `<WrapperName>Keys` enum, and the generated method is `Refresh(CultureInfo?)`, which updates the source culture before raising notifications. Otherwise the generated method is `Refresh()`.
- `[ResourceTypeWrapper]` works independently of `[ResourceTypeMarkup]`. When both attributes are applied to the same target, the markup generator supplies the `Instance` singleton and the markup extension.

### TypeWrapper

`[TypeWrapper]` generates a forwarding wrapper around another class.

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

- Public properties and methods of the wrapped type and its base classes are forwarded. Static members remain static and forward to the wrapped type.
- When the wrapped type has an accessible public parameterless constructor, the generated wrapper also exposes a parameterless constructor that creates a new wrapped instance.
- Instance methods returning the wrapped type return the current wrapper instance for fluent chaining; static methods returning the wrapped type return a new wrapper.
- `init`-only setters and unsafe members are not forwarded.
- Member name conflicts and invalid declarations produce a `POLITE004` diagnostic.

### TypeMapper

`[TypeMapper]` generates a partial mapping class for another class. The generated constructor copies public source properties into generated properties, and `To<SourceTypeName>()` (for example, `ToPerson()`) writes the values back to the private source instance and returns it.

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

[TypeMapper(typeof(Address))]
public partial class AddressModel { }

[TypeMapper(typeof(Person))]
public partial class PersonModel { }

// var model = new PersonModel(person);
// model.Name = "Updated";
// model.Address.City = "Seattle";
// Person result = model.ToPerson();
```

- Only public source properties are mapped. Generated getters and setters match the readability and writability of the source property.
- XML documentation and regular comments from mapped source properties are copied to the generated properties.
- The private source field and set-only backing fields carry `DebuggerBrowsable(Never)` and `EditorBrowsable(Never)`.
- Object properties use the `[TypeMapper]` class for their type when one exists; otherwise the original type is used and the value is copied as-is.
- Collection, array, and dictionary properties (such as `List<T>`, `IEnumerable<T>`, `HashSet<T>`, `ObservableCollection<T>`, `Collection<T>`, `ReadOnlyCollection<T>`, `ReadOnlyObservableCollection<T>`, `Queue<T>`, `Stack<T>`, `LinkedList<T>`, `ConcurrentBag<T>`, `ImmutableArray<T>`, `ImmutableList<T>`, `Dictionary<TKey, TValue>`, `ReadOnlyDictionary<TKey, TValue>`, and `ImmutableDictionary<TKey, TValue>`) are recreated and populated during mapping. The declared collection type is preserved when it can be constructed, and element, key, and value types follow the same mapping rules.
- Read-only collection properties without a public setter are written back by `To<SourceTypeName>()` by clearing and repopulating the source collection when the collection supports clearing and adding (for example `List<T>`, `HashSet<T>`, `ObservableCollection<T>`, `Queue<T>`, `Stack<T>`, `LinkedList<T>`, `Dictionary<TKey, TValue>`, and mutable collection interfaces). Collection types that cannot be cleared and populated (arrays, `ReadOnlyCollection<T>`, `ReadOnlyObservableCollection<T>`, `IReadOnlyList<T>`, `ImmutableList<T>`, `ReadOnlyDictionary<TKey, TValue>`, `ImmutableDictionary<TKey, TValue>`, and so on) are treated as read-only and are not written back.
- `To<SourceTypeName>()` is named after the mapped source type and returns the private source instance.
- Invalid declarations produce a `POLITE005` diagnostic.

### Fluent extensions

`Fluent.With<T>()` and `Fluent.With<T>(T target)` register a type for fluent extension method generation and return the instance being configured.

```csharp
using System.Windows;
using System.Windows.Controls;
using Polite;

// var window = Fluent.With<Window>()
//     .Title("Polite")
//     .Left(10)
//     .Content("Body")
//     .Width(320);
//
// var button = Fluent.With(new Button()).IsDefault(true).Content("Click");
// button.OnClick((sender, args) => { });
```

- Extension classes are generated only for types actually used with `Fluent.With<T>()` or `Fluent.With<T>(T)` and for every class in their base chain, stopping before `object`. Types that are not used are not generated.
- For example, using `Button` generates extensions for `Button`, `ButtonBase`, `ContentControl`, `Control`, `FrameworkElement`, and `UIElement`.
- `internalGeneration` defaults to `true` and generates `public static class _<TypeName>PublicExtension`. Pass `internalGeneration: false` to generate `internal static class _<TypeName>InternalExtension`. If both variants are requested, the public variant is generated.
- Every public writable property becomes a method that assigns the value and returns the same instance. Every public event becomes an `On<EventName>` method that subscribes the handler and returns the same instance.
- Read-only, `init`-only, static, indexer, explicit interface, and inaccessible members are skipped, as are `[Experimental]` and `[Obsolete]` types and members. Obsolete properties and events are not generated.
- Generic types are skipped, and an extension class that already exists in source is not generated again.

### DependencyProperty

`[DependencyProperty]` generates a WPF dependency property for a `partial` property declaration.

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

- Supports default values, change and coerce callbacks, `FrameworkPropertyMetadataOptions`, `UpdateSourceTrigger`, and read-only properties.
- Getter-only properties and properties declared with `IsReadOnly = true` are registered as read-only. A private setter is supported on read-only properties through the generated property key.
- The annotated property and every enclosing type must be `partial`, and the containing type must derive from `DependencyObject`.
- Invalid declarations produce a `POLITE003` diagnostic.

### RoutedEvent

`[RoutedEvent]` generates a registered routed event for a `partial` event declaration.

```csharp
using System.Windows;
using Polite.Wpf;

public partial class GeneratedControl : UIElement
{
    [RoutedEvent]
    public partial event RoutedEventHandler? Activated;
}
```

- The generated event registers the routed event and wires `AddHandler` and `RemoveHandler` for the event declaration.
- Invalid declarations produce a `POLITE001` diagnostic.

### ResourceTypeMarkup

`[ResourceTypeMarkup]` generates a WPF markup extension that binds to a resource wrapper's `Instance` singleton, or to a standalone resource type when `[ResourceTypeWrapper]` is not applied.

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

// <TextBlock Text="{polite:AppStringsView Key=Greeting}" />
// var extension = new AppStringsViewExtension(AppStringsViewKeys.Greeting);
```

- The target must be a non-static partial class. `[ResourceTypeWrapper]` is optional: when it is absent, the markup generator emits `<Target>Keys` using `MarkupType`'s static properties as keys when specified, and emits `public static <Target> Instance` when no accessible static `Instance` exists.
- The generator emits a sealed `<ClassName>Extension` markup extension in the same namespace. It owns a single `Binding` with `Source = <Target>.Instance`; its `Key` property is typed as `<ClassName>Keys` and updates the binding path, and `ProvideValue` returns `binding.ProvideValue(serviceProvider)`.
- Assembly-level `XmlnsDefinition` and `XmlnsPrefix` attributes are emitted once per namespace for the `MarkupType` namespace, or for the target namespace when `MarkupType` is omitted. The generated prefix is `polite`.
- Invalid declarations produce a `POLITE002` diagnostic.

## WPF runtime

### Converters

`Polite.Wpf` provides reusable `IValueConverter` implementations, a static `Converters` class with ready-to-use presets, and markup extensions for inline converter configuration. Converter base classes derive from `MarkupExtension`, so converters can be used directly in XAML bindings or declared as resources.

```xml
<Window xmlns:polite="clr-namespace:Polite.Wpf;assembly=Polite.Wpf">
    <Window.Resources>
        <!-- Stateful converters configured as resources. -->
        <polite:If x:Key="IfConverter" True="Yes" False="No" />

        <polite:Switch x:Key="SwitchConverter" DefaultValue="Unknown">
            <polite:Switch.Cases>
                <polite:Case Compare="Active" Value="Enabled" />
                <polite:Case Compare="Inactive" Value="Disabled" />
            </polite:Switch.Cases>
        </polite:Switch>
    </Window.Resources>

    <StackPanel>
        <!-- Inline converter configured through its markup extension. -->
        <TextBlock Text="{Binding Status,
                       Converter={polite:EqualConverter Compare=Active,
                           True={x:Static Visibility.Collapsed},
                           False={x:Static Visibility.Visible}}}" />

        <TextBlock Text="{Binding Name}"
                   Visibility="{Binding HasName,
                       Converter={x:Static polite:Converters.BooleanToVisibility}}" />
    </StackPanel>
</Window>
```

#### Static presets

Use `{x:Static polite:Converters.<Name>}` for the following presets:

- Boolean and object-state: `BooleanReverse`, `IsNull`, `IsNotNull`, `IsNullOrEmpty`, `IsNotNullOrEmpty`, `IsNullOrWhiteSpace`, `IsNotNullOrWhiteSpace`.
- Visibility: `BooleanToVisibility`, `BooleanToVisibilityReverse`, `IsNullToVisibility`, `IsNotNullToVisibility`, `IsNullOrEmptyToVisibility`, `IsNotNullOrEmptyToVisibility`, `IsNullOrWhiteSpaceToVisibility`, `IsNotNullOrWhiteSpaceToVisibility`.
- Comparison to visibility: `EqualToVisibility`, `GreaterThanToVisibility`, `GreaterThanOrEqualToVisibility`, `LessThanToVisibility`, `LessThanOrEqualToVisibility`, `NotEqualToVisibility`.
- Enum and media: `GetEnumDescription`, `GetEnumDisplayName`, `ColorConverter`, `BrushConverter`.

#### Converter types

- `ValueConverterBase<TInput, TParameter>` is the strongly typed base for converters that validate the binding value and converter parameter before conversion.
- `BooleanConverter`, `NullConverter`, `NotNullConverter`, `NullOrEmptyConverter`, `NotNullOrEmptyConverter`, `NullOrWhiteSpaceConverter`, and `NotNullOrWhiteSpaceConverter` evaluate common state checks.
- `CompareConverter` exposes the `Compare` value and supports equal, not-equal, greater-than, greater-than-or-equal, less-than, and less-than-or-equal comparisons through `EqualConverter`, `NotEqualConverter`, `GreaterThanConverter`, `GreaterThanOrEqualConverter`, `LessThanConverter`, and `LessThanOrEqualConverter`.
- `RangeConverter` and `OutOfRangeConverter` test numeric values using `MinValue`, `MaxValue`, and `IncludeEquals`. `OutOfRangeConverter` treats `NaN` as not out of range.
- `If` selects `True` or `False` for a boolean input. `Switch` maps matching `Case.Compare` values to `Case.Value` and falls back to `DefaultValue`; matching is based on hash codes.
- `CollectionCountConverter` returns `0` for a null collection, uses `ICollection.Count` when available, and otherwise enumerates the input.
- `EnumDescriptionConverter` and `EnumDisplayNameConverter` read `[Description]` and `[DisplayName]` metadata.
- `ColorConverter` and `BrushConverter` parse string values and cache parsed results; `MediaConverter<TDefault>` exposes the fallback `Null` value.
- `CompositeConverter` chains multiple converters in order. `FuncConverter` wraps delegates and supports implicit conversion from compatible functions.
- `DebugConverter` and `PrintConverter` trace values while passing them through unchanged.

### Markup extensions

`Polite.Wpf` includes the following markup extensions in the `Polite.Wpf` namespace:

- `ColorExtension` creates a `Color` from `R`, `G`, `B`, and `A` values (alpha defaults to 255).
- `SolidColorBrushExtension` creates a `SolidColorBrush` from a `Color` and an optional `Opacity`.
- `ResourceExtension` looks up an application resource by `ResourceKey` and returns `DependencyProperty.UnsetValue` when the resource is missing.
- `DataExtension<T>` and the typed extensions (`BooleanExtension`, `StringExtension`, `ByteExtension`, `SByteExtension`, `Int16Extension`, `UInt16Extension`, `Int32Extension`, `UInt32Extension`, `Int64Extension`, `UInt64Extension`, `SingleExtension`, `DoubleExtension`, `DecimalExtension`, and `CharExtension`) provide typed values in XAML.
- `EasingFunctionExtensions.WithEasing` applies an `EasingMode` to an `EasingFunction`; linear easing maps to `null`.
- `TransformGroupExtensions` provides `TryAdd<T>` and `TryIndexOf<T>`, and `VisualTransformExtensions` provides `TryAppend<T>` and `TryIndex<T>` for transform collections.

### Controls and binding helpers

- `BindingAgent` is a `Freezable` with a `DataContext` dependency property for sharing inherited data contexts across visual trees.
- `EnumComboBox` derives from `ComboBox` and exposes `EnumType`, two-way `EnumValue`, two-way `EmptyValue` (default `"None"`), and two-way `IgnoreValues`. It raises the bubbling `SelectionEnumValueChanged` routed event with `SelectionChangedRoutedEventArgs` containing `NewValue` and `OldValue`.
- `IndexSelector` derives from `Panel` and exposes `SelectedIndex` (default `-1`), `AnimationOffset` (default `100`), and `AnimationDuration` (default `350 ms`) for animated item selection.

## Runtime library

### Commands

The `Polite` namespace provides synchronous and asynchronous relay commands for view models and other command consumers.

```csharp
using System;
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

- `IRelayCommand` and `IRelayCommand<T>` expose `CanExecute()`, `Execute()`, and `IsExecuting`.
- `IRelayCommandAsync` and `IRelayCommandAsync<T>` expose `CanExecute()`, `ExecuteAsync()`, and `IsExecuting`.
- `RelayCommand` and `RelayCommand<T>` accept an optional `canExecute` predicate and support implicit conversion from matching `Action` delegates.
- `RelayCommandAsync` and `RelayCommandAsync<T>` accept an optional `canExecute` predicate and use `TaskEx` as the asynchronous return type. `TaskEx` aliases `ValueTask` on modern target frameworks and `Task` on `netstandard2.0`.
- `RelayCommand.SetGlobalCommandExceptionCallback` registers a callback for command execution exceptions.

### Contexts

`Polite` provides thread-safe typed contexts for passing state between components and activities.

```csharp
using Polite;

var context = new Context();
context.SetValue("userId", 42);
int id = context.GetValue<int>("userId");
bool found = context.TryGetValue("userId", out int value);
```

- `IContext` supports both type-keyed values (`GetValue<T>()`, `SetValue<T>(T)`, `TryGetValue<T>(out T)`) and explicitly keyed values (`GetValue<T>(string key)`, `SetValue<T>(string key, T value)`, `TryGetValue<T>(string key, out T value)`).
- `ContextBase` stores values in a `ConcurrentDictionary` and validates keys. Missing values throw `InvalidOperationException`, invalid keys throw `ArgumentException`, and operations on a disposed context throw `ObjectDisposedException`.
- `Context` is the general-purpose implementation. `ApplicationContext` implements `IApplicationContext` for application-scoped state.

### Configuration

`Polite` provides JSON-backed configuration with dot-separated key paths and optional change monitoring.

```csharp
using Polite;

IConfiguration config = ConfigurationFactory.GetConfiguration("configs/app.json", autoMonitor: true);
int port = config.Read("server.port", 8080);
config.Write("server.port", 9090);
```

- `ConfigurationFactory.GetConfiguration` creates or returns a cached configuration for the full file path. The configuration directory is created when missing, and files are read and written as UTF-8 JSON.
- `IConfiguration` exposes `Read<T>(string key)`, `Write<T>(string key, T value)`, `Read<T>(string key, T value)`, and `Reload()`.
- `Read(key, defaultValue)` writes the default value when the key is missing.
- `autoMonitor: true` monitors the file for changes; `Reload()` forces a reload.

### Logging

`Polite` includes an asynchronous file logger with category-based caching and configurable retention.

```csharp
using System;
using Polite;

var logger = this.GetLogger("Application");
logger.Info("Started at {0}", DateTime.Now);
logger.Error("Operation failed: {0}", "details");
```

- `ILogger` exposes `Trace`, `Debug`, `Info`, `Warn`, `Error`, `Fatal`, and `Log(LoggerLevel, string, params object[])`.
- `LoggerLevel` defines ordered severity levels: `Trace` (1), `Debug` (2), `Info` (4), `Warn` (8), `Error` (16), and `Fatal` (32). The default minimum level is `Info`.
- `LoggerFactory` extension methods include `GetLogger<T>(this T host, string category)` and an overload that accepts a `Func<string>` log file name generator.
- Category loggers are cached per host label and category, with one shared writer per category. Records are queued and written asynchronously.
- Logger settings are read from `configs/logger.json`. Defaults include `max_file_size` (2 MB, clamped to at least 0.5 MB), `min_logger_level` (`Info`), and `record_day` (`-1`, retention disabled).
- When no category file name is configured, output falls back to `..\logs\<category>`.

### Events

`Polite` provides typed synchronous and asynchronous event hubs with channel support and configurable dispatch policies.

```csharp
using System;
using Polite;

var events = new EventManager();
var changed = events.GetEvent<string>();
using var subscription = changed.Subscribe(value => Console.WriteLine(value));
changed.Publish("updated");

var asyncChanged = events.GetAsyncEvent<string>();
await asyncChanged.PublishAsync("updated");
```

- `IEventManager` exposes `GetEvent<T>()` and `GetAsyncEvent<T>()`, creating event instances on demand.
- `IEvent<TEvent>` exposes `Subscribe`, channel-specific `Subscribe(string channel, ...)`, `Publish`, and `Publish(string channel, ...)`.
- `IAsyncEvent<TEvent>` exposes task-based `Subscribe` overloads and `PublishAsync` overloads.
- Subscriptions return `IUnsubscrible`, which provides `Unsubscribe()` and implements `IDisposable`.
- `EventThreadPolicy` supports `Current`, `PublishThread`, and `NewThread`. `Current` dispatches through a captured `SynchronizationContext` when available, otherwise inline; `NewThread` queues work to the thread pool.
- Event dispatch iterates a snapshot of subscribers in reverse subscription order. Inline subscriber exceptions propagate to the publisher.

### Activities

`Polite` provides composable activity primitives for sequential and parallel workflows.

```csharp
using System.Threading.Tasks;
using Polite;

var activity = new CompositeActivity("root");
activity.Add("delay", async context => await Task.Delay(10));
await activity.RunAsync(new Context());
```

- `Activity` is the abstract base type and defines `Name` and `RunAsync(IContext)`.
- `CompositeActivity` runs its child activities sequentially.
- `ParallelActivity` queues child activities to the thread pool and waits for all of them. Failures are propagated after all children complete.
- `FuncTaskActivity` wraps `Func<IContext, Task>`, and `ActionActivity` wraps `Action<IContext>`.
- `ActivityExtensions.Add` adds delegate activities or existing activity collections to a `CompositeActivity`.

### Pools

`Polite` includes reusable array and object pools.

```csharp
using Polite;

byte[] array = SimpleArrayPool<byte>.Shared.Rent(100);
SimpleArrayPool<byte>.Shared.Return(array);

SimpleObjectPool<MyBuffer>.Register<MyBuffer>();
MyBuffer buffer = SimpleObjectPool<MyBuffer>.Shared.Rent();
SimpleObjectPool<MyBuffer>.Shared.Return(buffer);
```

- `SimpleArrayPool<T>` provides a shared pool with power-of-two bucket sizing, a minimum array length of 2, a 32-bucket table, per-thread caching up to 2048 elements, and up to 256 arrays per shared bucket. `Rent` rejects negative lengths.
- `SimpleObjectPool<T>` pools reference types. `Shared` throws `InvalidOperationException` until the pool is registered. Use `Register(IPooledObjectPolicy<T>)` or `Register<Target>()` where `Target : class, T, new()`.
- The default `MaximumRetained` count is `Environment.ProcessorCount * 4`. Objects implementing `IResettable` are reset when returned.

### Type conversion

`Polite` provides a typed conversion facade with built-in conversions and custom converter registration.

```csharp
using System;
using Polite;

int number = "42".Typed().To<int>();
Console.WriteLine(number.Typed().To<string>());

TypeConverterExtensions.ConvertRegister<Version, string>(v => v.ToString());
string text = new Version(1, 2).Typed().To<string>();
```

- `value.Typed()` returns `TypedConversion<TFrom>`, which exposes `To<TTo>()` and `To<TTo>(CultureInfo?)`.
- `ConvertRegister<TFrom, TTo>(Func<TFrom, TTo>)` registers a custom converter.
- `TypedConverterCache<TFrom, TTo>` caches resolved converters.
- Unsupported or invalid conversions throw `InvalidCastException`; checked numeric conversions can also throw `OverflowException` when a value does not fit the target type.

### Utilities and extensions

- `CommandQueue<T>` and `AsyncCommandQueue<T>` queue and execute `ICommandItem` and `IAsyncCommandItem` work items through `Append`, `AppendRange`, and `Execute` or `ExecuteAsync`.
- `Defer` schedules deferred work through `Deferred(TimeSpan)` or `Deferred(double milliseconds)` and `Invoke` overloads that return an `IDeferredToken` disposable. Deferred work requires a positive delay.
- `XTimer` manages named time anchors through `SetAnchor()`, `SetCountdownAnchor(long)`, and `SetAnchor(string, TimeAnchor?)`. Anchors are consumed once by `GetAnchor(string)`.
- `PerceivableChangedCollection<T>`, `SpinWaitLocker`, `SyncNotify<T>`, `TaskCompletionSource`, `Thrower`, and `Folder` provide supporting collection, synchronization, and utility helpers.
- `EnumerableExtensions` includes `LeftJoin`, `RightJoin`, `Shuffle`, `WhereIf`, `IndexOf`, `TryIndexOf`, `IndexOfMany`, `Paginate`, `ForEach`, `ForEachAsync`, `Join`, `Chunk`, `MaxBy`, `MinBy`, `AddRange`, and read-only collection, list, and dictionary helpers.
- `DateTimeExtensions` provides beginning and end helpers for minutes, hours, days, months, and years.
- `MathExtensions` provides numeric coercion, rounding, base conversion, and numeric type checks.
- `StringExtensions` provides null, empty, and whitespace checks plus culture-aware `Contains<T>` comparisons.
- `ReaderWriterLockSlimExtensions`, `SemaphoreSlimExtensions`, `ReflectionExtensions`, `SynchronizationContextExtensions`, and `ThreadPoolExtensions` provide additional infrastructure helpers.
- `TaskExtensions` in the `System.Threading` namespace adds awaitable support for task completion sources, sequences of tasks, `TimeSpan` delays, and `SafeDelayAsync`, which returns a task-like boolean result that is `true` on completion and `false` on cancellation or failure.

## Diagnostics

Diagnostic IDs are scoped by package and generator; the same ID can be emitted by different generators in different packages.

### Polite

| ID | Generator | Severity | Message |
| --- | --- | --- | --- |
| `POLITE001` | `RelayCommandGenerator` | Error | Cannot generate binding command |
| `POLITE003` | `ResourceTypeWrapperGenerator` | Error | Cannot generate resource type wrapper |
| `POLITE004` | `TypeWrapperGenerator` | Error | Cannot generate type wrapper |
| `POLITE005` | `TypeMapperGenerator` | Error | Cannot generate type mapping |

### Polite.Wpf

| ID | Generator | Severity | Message |
| --- | --- | --- | --- |
| `POLITE001` | `RoutedEventGenerator` | Error | Invalid routed event declaration |
| `POLITE002` | `ResourceTypeMarkupGenerator` | Error | Cannot generate resource type markup extension |
| `POLITE003` | `DependencyPropertyGenerator` | Error | Invalid dependency property declaration |

## License

PoliteLibrary is licensed under the MIT License. See [LICENSE](LICENSE) for details.

Copyright (c) 2026 Xtremly.
