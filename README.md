# PoliteLibrary
polite library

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

Use `[ObservableStatic]` to create a bindable view of an accessible static class or strongly typed resource class. The annotated class must be a non-static, non-abstract, non-generic, top-level `partial` class with a parameterless constructor.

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

[ObservableStatic(typeof(AppSettings))]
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
