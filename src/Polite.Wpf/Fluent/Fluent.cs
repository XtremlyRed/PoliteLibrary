using System.Windows;

namespace Polite.Wpf;

public static class Fluent
{
    public static T With<T>() where T : DependencyObject, new()
    {
        return new T();
    }
    public static T With<T>(T dependencyObject) where T : DependencyObject
    {
        return dependencyObject ?? throw new ArgumentNullException(nameof(dependencyObject), "dependencyObject cannot be null.");
    }
}
