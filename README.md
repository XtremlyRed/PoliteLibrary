# PoliteLibrary
polite library

## Generated relay commands

Annotate an instance method in a `partial` class with `[RelayCommand]` to generate a lazily cached public command property. Every enclosing type must also be partial and cannot be file-local. The default name removes a trailing `Async`, then adds `Command` unless it already ends in `Command`. All valid commands declared in the same type are emitted into one generated file, including commands from separate partial declarations.

```csharp
public partial class ViewModel
{
    [RelayCommand("SaveCommand", nameof(CanSave))]
    private async Task SaveAsync(string? value) { /* save value */ }

    private bool CanSave(string? value) => value is not null;
}
```

Methods may take zero or one by-value parameter and return `void`, `Task`, `ValueTask`, `Task<T>`, or `ValueTask<T>`; `async void` is not supported. An optional predicate must be an instance method declared on the same class, return `bool` by value, and accept the same parameter type. The property implements `IRelayCommand` or `IRelayCommandAsync`, with the corresponding type parameter when present. Invalid declarations and name conflicts produce a `POLITE001` diagnostic. The generic parameter type must be valid and sufficiently accessible for the generated public property.

## Static lenses

Annotate a non-static, non-abstract, non-generic, top-level partial class with a parameterless constructor to create a binding view for an accessible static class or strongly typed resource class:

```csharp
[ObservableStatic(typeof(MyStaticClass))]
internal partial class SettingsView { }
```

This implements the binding properties, `INotifyPropertyChanged`, `Instance`, and `GetString` directly on `SettingsView`, and generates `SettingsViewKeys` in the same namespace. Use `SettingsView.Instance` for binding and `SettingsView.GetString(SettingsViewKeys.Key)` for string values. Accessible static fields and readable properties become read-only properties. Their types must be publicly accessible. Available XML documentation for source members is copied to the corresponding properties and enum members.

Strongly typed `.resx` classes marked with `GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", ...)` retain `Culture` and `Refresh(CultureInfo? culture)`, which sets the culture and raises change notifications. For other static classes, call parameterless `Refresh()` after changing source values to notify bindings for every generated property; changes are not observed automatically. `GetString` returns string-valued members, throws for other types, and rejects unknown enum values. Invalid declarations and name conflicts produce `POLITE002` diagnostics. 
