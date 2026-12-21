namespace Polite;

/// <summary>Generates a lazily initialized command property for the annotated method.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class RelayCommandAttribute : Attribute
{
    /// <summary>Uses the method name to determine the command property name.</summary>
    public RelayCommandAttribute() { }

    /// <summary>Specifies the command property name and optional execution predicate method.</summary>
    /// <param name="commandName">The generated command property name.</param>
    /// <param name="canExecuteMethodName">The optional name of the method that determines executability.</param>
    public RelayCommandAttribute(string commandName, string? canExecuteMethodName = null)
    {
        CommandName = commandName;
        CanExecuteMethodName = canExecuteMethodName;
    }

    /// <summary>The generated property name, or null when the parameterless constructor is used.</summary>
    public string? CommandName { get; }

    /// <summary>The name of a compatible Boolean predicate method, if specified.</summary>
    public string? CanExecuteMethodName { get; }
}
