using System.Windows;

namespace Polite.Wpf;

/// <summary>Requests a routed event implementation for a partial event.</summary>
[AttributeUsage(AttributeTargets.Event)]
public class RoutedEventAttribute : Attribute
{
    /// <summary>Initializes the attribute with the event's routing strategy.</summary>
    /// <param name="routingStrategy">The routing strategy used when the event is raised.</param>
    public RoutedEventAttribute(RoutingStrategy routingStrategy = RoutingStrategy.Bubble)
    {
        RoutingStrategy = routingStrategy;
    }

    /// <summary>Gets the routing strategy for the generated routed event.</summary>
    public RoutingStrategy RoutingStrategy { get; }
}
