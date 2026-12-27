using System.Windows;
using System.Windows.Data;
using Binding = System.Windows.Data.Binding;

namespace Polite.Wpf;

/// <summary>
/// Provides a fluent API for building a WPF <see cref="DataTemplate"/>.
/// </summary>
/// <remarks>
/// The builder configures the template's data type, visual tree root, template-scoped resources, and
/// property, data, event, and multi-condition triggers. Every configuration method returns the same
/// builder so calls can be chained. A root element must be assigned with
/// <see cref="Root(Type, Action{TemplateElementBuilder}?)"/> before <see cref="Build"/> is called.
/// </remarks>
public sealed class DataTemplateBuilder
{
    private readonly DataTemplate template;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataTemplateBuilder"/> class around an existing template.
    /// </summary>
    /// <param name="template">The data template to configure.</param>
    internal DataTemplateBuilder(DataTemplate template)
    {
        this.template = template;
    }

    /// <summary>
    /// Gets the type or key that identifies the data type targeted by the template, or <see langword="null"/> when unset.
    /// </summary>
    public object? DataType => template.DataType;

    /// <summary>
    /// Assigns the type that identifies the data type targeted by the template.
    /// </summary>
    /// <param name="dataType">The type of data rendered by the template.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder SetDataType(Type dataType)
    {
        template.DataType = dataType;
        return this;
    }

    /// <summary>
    /// Assigns <typeparamref name="TData"/> as the type that identifies the data type targeted by the template.
    /// </summary>
    /// <typeparam name="TData">The type of data rendered by the template.</typeparam>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder SetDataType<TData>()
    {
        return SetDataType(typeof(TData));
    }

    /// <summary>
    /// Assigns a root element of type <typeparamref name="TElement"/> to the template's visual tree.
    /// </summary>
    /// <typeparam name="TElement">The type of the root framework element.</typeparam>
    /// <param name="configure">An optional callback that configures the root element's properties and children.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder Root<TElement>(Action<TemplateElementBuilder>? configure = null)
        where TElement : FrameworkElement
    {
        return Root(typeof(TElement), configure);
    }

    /// <summary>
    /// Assigns a root element of the specified type to the template's visual tree.
    /// </summary>
    /// <param name="elementType">The type of the root framework element.</param>
    /// <param name="configure">An optional callback that configures the root element's properties and children.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="elementType"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The root element is created through a <see cref="FrameworkElementFactory"/>, which is the
    /// programmatic equivalent of the template's XAML visual tree.
    /// </remarks>
    public DataTemplateBuilder Root(Type elementType, Action<TemplateElementBuilder>? configure = null)
    {
        if (elementType is null)
        {
            throw new ArgumentNullException(nameof(elementType));
        }

        FrameworkElementFactory factory = new(elementType);
        configure?.Invoke(new TemplateElementBuilder(factory));
        template.VisualTree = factory;
        return this;
    }

    /// <summary>
    /// Merges resources produced by the specified builder into the template's resource dictionary.
    /// </summary>
    /// <param name="resources">The builder that produces the resources to merge.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder Resources(ResourceDictionaryBuilder resources)
    {
        template.Resources = MergeResources(template.Resources, resources.Build());
        return this;
    }

    /// <summary>
    /// Creates and configures a resource dictionary, then merges its resources into the template's resource dictionary.
    /// </summary>
    /// <param name="configure">A callback that receives a new resource dictionary builder and returns the configured builder.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder Resources(Func<ResourceDictionaryBuilder, ResourceDictionaryBuilder> configure)
    {
        ResourceDictionaryBuilder builder = new();
        return Resources(configure(builder));
    }

    /// <summary>
    /// Adds a property trigger that applies setters and actions when a dependency property equals the specified value.
    /// </summary>
    /// <param name="property">The dependency property evaluated by the trigger.</param>
    /// <param name="value">The value that activates the trigger.</param>
    /// <param name="configure">
    /// An optional callback that configures the trigger's setters and enter/exit actions.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder Trigger(DependencyProperty property, object? value, Action<TriggerBuilder>? configure = null)
    {
        Trigger trigger = new()
        {
            Property = property,
            Value = value,
        };

        configure?.Invoke(new TriggerBuilder(trigger.Setters, trigger.EnterActions, trigger.ExitActions));
        template.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Adds a data trigger that compares the value produced by a binding to the specified value.
    /// </summary>
    /// <param name="binding">The binding whose value is evaluated by the trigger.</param>
    /// <param name="value">The value that activates the trigger.</param>
    /// <param name="configure">
    /// An optional callback that configures the trigger's setters and enter/exit actions.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder DataTrigger(BindingBase binding, object? value, Action<TriggerBuilder>? configure = null)
    {
        DataTrigger trigger = new()
        {
            Binding = binding,
            Value = value,
        };

        configure?.Invoke(new TriggerBuilder(trigger.Setters, trigger.EnterActions, trigger.ExitActions));
        template.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Adds a data trigger that binds to the specified property path and compares the result to the specified value.
    /// </summary>
    /// <param name="path">The binding path relative to the element's data context.</param>
    /// <param name="value">The value that activates the trigger.</param>
    /// <param name="configure">
    /// An optional callback that configures the trigger's setters and enter/exit actions.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder DataTrigger(string path, object? value, Action<TriggerBuilder>? configure = null)
    {
        return DataTrigger(new Binding(path), value, configure);
    }

    /// <summary>
    /// Adds an event trigger that runs actions when the specified routed event occurs.
    /// </summary>
    /// <param name="routedEvent">The routed event that activates the trigger.</param>
    /// <param name="configure">An optional callback that configures the trigger's actions.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder EventTrigger(RoutedEvent routedEvent, Action<EventTriggerBuilder>? configure = null)
    {
        EventTrigger trigger = new(routedEvent);
        configure?.Invoke(new EventTriggerBuilder(trigger.Actions));
        template.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Adds a multi-condition property trigger configured by the specified callback.
    /// </summary>
    /// <param name="configure">A callback that adds conditions, setters, and actions to the trigger.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder MultiTrigger(Action<MultiTriggerBuilder> configure)
    {
        MultiTrigger trigger = new();
        configure(new MultiTriggerBuilder(trigger));
        template.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Adds a multi-condition data trigger configured by the specified callback.
    /// </summary>
    /// <param name="configure">A callback that adds conditions, setters, and actions to the trigger.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public DataTemplateBuilder MultiDataTrigger(Action<MultiDataTriggerBuilder> configure)
    {
        MultiDataTrigger trigger = new();
        configure(new MultiDataTriggerBuilder(trigger));
        template.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Returns the underlying <see cref="DataTemplate"/> instance.
    /// </summary>
    /// <returns>The data template populated by this builder.</returns>
    /// <exception cref="InvalidOperationException">No root element has been assigned to the template's visual tree.</exception>
    /// <remarks>
    /// The returned instance is the builder's live template, not a snapshot or copy.
    /// </remarks>
    public DataTemplate Build()
    {
        if (template.VisualTree is null)
        {
            throw new InvalidOperationException("A data template requires a root element. Call Root before Build.");
        }

        return template;
    }

    /// <summary>
    /// Merges a resource dictionary into an existing dictionary without discarding existing entries.
    /// </summary>
    /// <param name="existing">The existing resource dictionary, or <see langword="null"/> when none exists.</param>
    /// <param name="added">The resource dictionary whose entries and merged dictionaries are added.</param>
    /// <returns>
    /// <paramref name="added"/> when <paramref name="existing"/> is <see langword="null"/> or empty;
    /// otherwise <paramref name="existing"/> after the entries are merged into it.
    /// </returns>
    /// <remarks>
    /// Entries from <paramref name="added"/> overwrite entries with the same key in <paramref name="existing"/>.
    /// </remarks>
    internal static ResourceDictionary MergeResources(ResourceDictionary? existing, ResourceDictionary added)
    {
        if (existing is null || existing.Count == 0)
        {
            return added;
        }

        foreach (object? key in added.Keys)
        {
            if (key is not null)
            {
                existing[key] = added[key];
            }
        }

        foreach (ResourceDictionary mergedDictionary in added.MergedDictionaries)
        {
            existing.MergedDictionaries.Add(mergedDictionary);
        }

        return existing;
    }
}

/// <summary>
/// Configures an element created through a <see cref="FrameworkElementFactory"/> inside a data template's visual tree.
/// </summary>
/// <remarks>
/// Instances are passed to the callbacks of <see cref="DataTemplateBuilder.Root(Type, Action{TemplateElementBuilder}?)"/>
/// and <see cref="Child(Type, Action{TemplateElementBuilder}?)"/>.
/// </remarks>
public sealed class TemplateElementBuilder
{
    private readonly FrameworkElementFactory factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="TemplateElementBuilder"/> class around a framework element factory.
    /// </summary>
    /// <param name="factory">The factory that creates the template element.</param>
    internal TemplateElementBuilder(FrameworkElementFactory factory)
    {
        this.factory = factory;
    }

    /// <summary>
    /// Assigns a name to the element so that triggers and bindings can target it.
    /// </summary>
    /// <param name="name">The element name.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    /// <remarks>
    /// The name is assigned to both <see cref="FrameworkElementFactory.Name"/> and
    /// <see cref="FrameworkElement.NameProperty"/>, which keeps the factory's name lookup and the
    /// element's own <see cref="FrameworkElement.Name"/> property in sync.
    /// </remarks>
    public TemplateElementBuilder Name(string name)
    {
        factory.Name = name;
        factory.SetValue(FrameworkElement.NameProperty, name);
        return this;
    }

    /// <summary>
    /// Assigns the text content of the element when it supports a text property.
    /// </summary>
    /// <param name="text">The text to display.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    /// <remarks>
    /// This sets <see cref="FrameworkElementFactory.Text"/> directly and is typically used for elements
    /// such as <see cref="System.Windows.Controls.TextBlock"/>.
    /// </remarks>
    public TemplateElementBuilder Text(string text)
    {
        factory.Text = text;
        return this;
    }

    /// <summary>
    /// Assigns a value to the specified dependency property on the element.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TemplateElementBuilder SetValue(DependencyProperty property, object? value)
    {
        factory.SetValue(property, value);
        return this;
    }

    /// <summary>
    /// Binds the specified dependency property to a binding.
    /// </summary>
    /// <param name="property">The dependency property to bind.</param>
    /// <param name="binding">The binding to apply to the property.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TemplateElementBuilder SetBinding(DependencyProperty property, BindingBase binding)
    {
        factory.SetBinding(property, binding);
        return this;
    }

    /// <summary>
    /// Binds the specified dependency property to a property path and optionally configures the binding.
    /// </summary>
    /// <param name="property">The dependency property to bind.</param>
    /// <param name="path">The binding path relative to the element's data context.</param>
    /// <param name="configure">An optional callback that customizes the created binding before it is applied.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TemplateElementBuilder SetBinding(DependencyProperty property, string path, Action<Binding>? configure = null)
    {
        Binding binding = new(path);
        configure?.Invoke(binding);
        return SetBinding(property, binding);
    }

    /// <summary>
    /// Assigns a dynamic resource reference to the specified dependency property.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="key">The resource key looked up in the element's resource chain.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TemplateElementBuilder SetResourceReference(DependencyProperty property, object key)
    {
        factory.SetResourceReference(property, key);
        return this;
    }

    /// <summary>
    /// Subscribes to a routed event on the element.
    /// </summary>
    /// <param name="routedEvent">The routed event to subscribe to.</param>
    /// <param name="handler">The delegate that handles the event.</param>
    /// <param name="handledEventsToo">
    /// <see langword="true"/> to invoke the handler even when the event has already been marked handled; otherwise <see langword="false"/>.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TemplateElementBuilder AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo = false)
    {
        factory.AddHandler(routedEvent, handler, handledEventsToo);
        return this;
    }

    /// <summary>
    /// Appends a child element of type <typeparamref name="TElement"/> to the element.
    /// </summary>
    /// <typeparam name="TElement">The type of the child framework element.</typeparam>
    /// <param name="configure">An optional callback that configures the child element's properties and children.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TemplateElementBuilder Child<TElement>(Action<TemplateElementBuilder>? configure = null)
        where TElement : FrameworkElement
    {
        return Child(typeof(TElement), configure);
    }

    /// <summary>
    /// Appends a child element of the specified type to the element.
    /// </summary>
    /// <param name="elementType">The type of the child framework element.</param>
    /// <param name="configure">An optional callback that configures the child element's properties and children.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="elementType"/> is <see langword="null"/>.</exception>
    public TemplateElementBuilder Child(Type elementType, Action<TemplateElementBuilder>? configure = null)
    {
        if (elementType is null)
        {
            throw new ArgumentNullException(nameof(elementType));
        }

        FrameworkElementFactory childFactory = new(elementType);
        configure?.Invoke(new TemplateElementBuilder(childFactory));
        factory.AppendChild(childFactory);
        return this;
    }
}
