namespace Polite;

/// <summary>Marks a method so a lazily created command property is generated for it.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class RelayCommandAttribute : Attribute
{
    /// <summary>Initializes the attribute using the annotated method name as the command property name.</summary>
    public RelayCommandAttribute() { }

    /// <summary>Initializes the attribute with an explicit command name and an optional executability predicate.</summary>
    /// <param name="commandName">The name to use for the generated command property.</param>
    /// <param name="canExecuteMethodName">The optional method name that supplies the command's execution check.</param>
    public RelayCommandAttribute(string commandName, string? canExecuteMethodName = null)
    {
        CommandName = commandName;
        CanExecuteMethodName = canExecuteMethodName;
    }

    /// <summary>Gets the explicit command property name, or <see langword="null"/> when the method name is used.</summary>
    public string? CommandName { get; }

    /// <summary>Gets the optional name of a compatible Boolean predicate method.</summary>
    public string? CanExecuteMethodName { get; }
}
