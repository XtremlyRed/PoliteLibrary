using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Creates and configures <see cref="DependencyObject"/> instances for fluent usage.
/// </summary>
/// <remarks>
/// The <c>Polite.Wpf.Generator</c> source generator emits <c>_&lt;TypeName&gt;Extensions</c> classes that
/// provide fluent methods for the public writable properties and events declared by each
/// <see cref="DependencyObject"/> type and its base class chain.
/// </remarks>
public static class Fluent
{
    /// <summary>
    /// Creates a new instance of <typeparamref name="T"/> for fluent configuration.
    /// </summary>
    /// <typeparam name="T">The <see cref="DependencyObject"/> type to create.</typeparam>
    /// <returns>The created instance.</returns>
    public static T With<T>() where T : DependencyObject, new()
    {
        return new T();
    }

    /// <summary>
    /// Returns the specified instance for fluent configuration.
    /// </summary>
    /// <typeparam name="T">The <see cref="DependencyObject"/> type of the instance.</typeparam>
    /// <param name="dependencyObject">The instance to configure.</param>
    /// <returns>The same <paramref name="dependencyObject"/> instance.</returns>
    public static T With<T>(T dependencyObject) where T : DependencyObject
    {
        return dependencyObject ?? throw new ArgumentNullException(nameof(dependencyObject), "dependencyObject cannot be null.");
    }
}
