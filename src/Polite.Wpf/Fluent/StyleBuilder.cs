using System.Windows;
using System.Windows.Data;
using Binding = System.Windows.Data.Binding;

namespace Polite.Wpf;

/// <summary>
/// Provides a fluent API for building a WPF <see cref="Style"/>.
/// </summary>
/// <remarks>
/// The builder supports target types, inheritance through <see cref="BasedOn(Style?)"/>, setters, event
/// setters, property and data triggers, event triggers, multi-condition triggers, and style-scoped
/// resources. Every configuration method returns the same builder so calls can be chained.
/// <see cref="Build"/> returns the live <see cref="Style"/> instance owned by the builder; WPF seals a
/// style when it is first used.
/// </remarks>
public sealed class StyleBuilder
{
    private readonly Style style;

    /// <summary>
    /// Initializes a new instance of the <see cref="StyleBuilder"/> class around an existing style.
    /// </summary>
    /// <param name="style">The style instance to configure.</param>
    internal StyleBuilder(Style style)
    {
        this.style = style;
    }

    /// <summary>
    /// Gets the type of element that the style targets, or <see langword="null"/> when no target type has been assigned.
    /// </summary>
    public Type? TargetType => style.TargetType;

    /// <summary>
    /// Assigns the type of element that the style targets.
    /// </summary>
    /// <param name="targetType">The type of element targeted by the style.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder SetTargetType(Type targetType)
    {
        style.TargetType = targetType;
        return this;
    }

    /// <summary>
    /// Assigns <typeparamref name="TTarget"/> as the type of element that the style targets.
    /// </summary>
    /// <typeparam name="TTarget">The type of element targeted by the style.</typeparam>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder SetTargetType<TTarget>()
    {
        return SetTargetType(typeof(TTarget));
    }

    /// <summary>
    /// Assigns the style that this style inherits setters and triggers from.
    /// </summary>
    /// <param name="basedOn">The base style, or <see langword="null"/> to clear the base style.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder BasedOn(Style? basedOn)
    {
        style.BasedOn = basedOn;
        return this;
    }

    /// <summary>
    /// Assigns the style produced by another builder as the style that this style inherits from.
    /// </summary>
    /// <param name="basedOn">The base style builder, or <see langword="null"/> to clear the base style.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder BasedOn(StyleBuilder? basedOn)
    {
        style.BasedOn = basedOn?.Build();
        return this;
    }

    /// <summary>
    /// Adds a setter that assigns a value to the specified dependency property.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder Setter(DependencyProperty property, object? value)
    {
        style.Setters.Add(new Setter(property, value));
        return this;
    }

    /// <summary>
    /// Adds a setter that assigns a value to a dependency property on a named element within a control template.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <param name="targetName">
    /// The name of the template element that receives the setter, or <see langword="null"/> to target the styled element itself.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder Setter(DependencyProperty property, object? value, string? targetName)
    {
        Setter setter = new(property, value);

        if (targetName is not null)
        {
            setter.TargetName = targetName;
        }

        style.Setters.Add(setter);
        return this;
    }

    /// <summary>
    /// Adds an event setter that subscribes to a routed event using the specified handler.
    /// </summary>
    /// <param name="routedEvent">The routed event to subscribe to.</param>
    /// <param name="handler">The delegate that handles the event.</param>
    /// <param name="handledEventsToo">
    /// <see langword="true"/> to invoke the handler even when the event has already been marked handled; otherwise <see langword="false"/>.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder EventSetter(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo = false)
    {
        EventSetter setter = new(routedEvent, handler);

        if (handledEventsToo)
        {
            setter.HandledEventsToo = true;
        }

        style.Setters.Add(setter);
        return this;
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
    public StyleBuilder Trigger(DependencyProperty property, object? value, Action<TriggerBuilder>? configure = null)
    {
        Trigger trigger = new()
        {
            Property = property,
            Value = value,
        };

        configure?.Invoke(new TriggerBuilder(trigger.Setters, trigger.EnterActions, trigger.ExitActions));
        style.Triggers.Add(trigger);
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
    public StyleBuilder DataTrigger(BindingBase binding, object? value, Action<TriggerBuilder>? configure = null)
    {
        DataTrigger trigger = new()
        {
            Binding = binding,
            Value = value,
        };

        configure?.Invoke(new TriggerBuilder(trigger.Setters, trigger.EnterActions, trigger.ExitActions));
        style.Triggers.Add(trigger);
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
    public StyleBuilder DataTrigger(string path, object? value, Action<TriggerBuilder>? configure = null)
    {
        return DataTrigger(new Binding(path), value, configure);
    }

    /// <summary>
    /// Adds an event trigger that runs actions when the specified routed event occurs.
    /// </summary>
    /// <param name="routedEvent">The routed event that activates the trigger.</param>
    /// <param name="configure">
    /// An optional callback that configures the trigger's actions.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    /// <remarks>
    /// Trigger actions such as <see cref="System.Windows.Media.Animation.BeginStoryboard"/> must be fully
    /// initialized (for example, with a <see cref="System.Windows.Media.Animation.Storyboard"/>) before
    /// the style is sealed.
    /// </remarks>
    public StyleBuilder EventTrigger(RoutedEvent routedEvent, Action<EventTriggerBuilder>? configure = null)
    {
        EventTrigger trigger = new(routedEvent);
        configure?.Invoke(new EventTriggerBuilder(trigger.Actions));
        style.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Adds a multi-condition property trigger configured by the specified callback.
    /// </summary>
    /// <param name="configure">A callback that adds conditions, setters, and actions to the trigger.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder MultiTrigger(Action<MultiTriggerBuilder> configure)
    {
        MultiTrigger trigger = new();
        configure(new MultiTriggerBuilder(trigger));
        style.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Adds a multi-condition data trigger configured by the specified callback.
    /// </summary>
    /// <param name="configure">A callback that adds conditions, setters, and actions to the trigger.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder MultiDataTrigger(Action<MultiDataTriggerBuilder> configure)
    {
        MultiDataTrigger trigger = new();
        configure(new MultiDataTriggerBuilder(trigger));
        style.Triggers.Add(trigger);
        return this;
    }

    /// <summary>
    /// Merges resources produced by the specified builder into the style's resource dictionary.
    /// </summary>
    /// <param name="resources">The builder that produces the resources to merge.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder Resources(ResourceDictionaryBuilder resources)
    {
        style.Resources = DataTemplateBuilder.MergeResources(style.Resources, resources.Build());
        return this;
    }

    /// <summary>
    /// Creates and configures a resource dictionary, then merges its resources into the style's resource dictionary.
    /// </summary>
    /// <param name="configure">A callback that receives a new resource dictionary builder and returns the configured builder.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public StyleBuilder Resources(Func<ResourceDictionaryBuilder, ResourceDictionaryBuilder> configure)
    {
        ResourceDictionaryBuilder builder = new();
        return Resources(configure(builder));
    }

    /// <summary>
    /// Returns the underlying <see cref="Style"/> instance.
    /// </summary>
    /// <returns>The style populated by this builder.</returns>
    /// <remarks>
    /// The returned instance is the builder's live style, not a snapshot or copy.
    /// </remarks>
    public Style Build()
    {
        return style;
    }
}

/// <summary>
/// Configures the setters and enter/exit actions of a <see cref="Trigger"/> or <see cref="DataTrigger"/>.
/// </summary>
/// <remarks>
/// Instances are created by <see cref="StyleBuilder.Trigger(DependencyProperty, object?, Action{TriggerBuilder}?)"/>,
/// <see cref="StyleBuilder.DataTrigger(BindingBase, object?, Action{TriggerBuilder}?)"/>,
/// <see cref="StyleBuilder.DataTrigger(string, object?, Action{TriggerBuilder}?)"/>, and the equivalent
/// <see cref="DataTemplateBuilder"/> trigger methods.
/// </remarks>
public sealed class TriggerBuilder
{
    private readonly SetterBaseCollection setters;
    private readonly TriggerActionCollection enterActions;
    private readonly TriggerActionCollection exitActions;

    /// <summary>
    /// Initializes a new instance of the <see cref="TriggerBuilder"/> class that writes to the trigger's collections.
    /// </summary>
    /// <param name="setters">The collection that receives setters applied while the trigger is active.</param>
    /// <param name="enterActions">The collection that receives actions executed when the trigger becomes active.</param>
    /// <param name="exitActions">The collection that receives actions executed when the trigger becomes inactive.</param>
    internal TriggerBuilder(SetterBaseCollection setters, TriggerActionCollection enterActions, TriggerActionCollection exitActions)
    {
        this.setters = setters;
        this.enterActions = enterActions;
        this.exitActions = exitActions;
    }

    /// <summary>
    /// Adds a setter that assigns a value to the specified dependency property while the trigger is active.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TriggerBuilder Setter(DependencyProperty property, object? value)
    {
        setters.Add(new Setter(property, value));
        return this;
    }

    /// <summary>
    /// Adds a setter that assigns a value to a dependency property on a named template element while the trigger is active.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <param name="targetName">
    /// The name of the template element that receives the setter, or <see langword="null"/> to target the styled element itself.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TriggerBuilder Setter(DependencyProperty property, object? value, string? targetName)
    {
        Setter setter = new(property, value);

        if (targetName is not null)
        {
            setter.TargetName = targetName;
        }

        setters.Add(setter);
        return this;
    }

    /// <summary>
    /// Adds an event setter that subscribes to a routed event while the trigger is active.
    /// </summary>
    /// <param name="routedEvent">The routed event to subscribe to.</param>
    /// <param name="handler">The delegate that handles the event.</param>
    /// <param name="handledEventsToo">
    /// <see langword="true"/> to invoke the handler even when the event has already been marked handled; otherwise <see langword="false"/>.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TriggerBuilder EventSetter(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo = false)
    {
        EventSetter setter = new(routedEvent, handler);

        if (handledEventsToo)
        {
            setter.HandledEventsToo = true;
        }

        setters.Add(setter);
        return this;
    }

    /// <summary>
    /// Adds an action that runs when the trigger becomes active.
    /// </summary>
    /// <param name="action">The trigger action to execute on activation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TriggerBuilder EnterAction(TriggerAction action)
    {
        enterActions.Add(action);
        return this;
    }

    /// <summary>
    /// Adds an action that runs when the trigger becomes inactive.
    /// </summary>
    /// <param name="action">The trigger action to execute on deactivation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TriggerBuilder ExitAction(TriggerAction action)
    {
        exitActions.Add(action);
        return this;
    }

    /// <summary>
    /// Adds multiple actions that run when the trigger becomes active.
    /// </summary>
    /// <param name="actions">The trigger actions to execute on activation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TriggerBuilder EnterActions(params TriggerAction[] actions)
    {
        foreach (TriggerAction action in actions)
        {
            enterActions.Add(action);
        }

        return this;
    }

    /// <summary>
    /// Adds multiple actions that run when the trigger becomes inactive.
    /// </summary>
    /// <param name="actions">The trigger actions to execute on deactivation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public TriggerBuilder ExitActions(params TriggerAction[] actions)
    {
        foreach (TriggerAction action in actions)
        {
            exitActions.Add(action);
        }

        return this;
    }
}

/// <summary>
/// Configures the actions of an <see cref="EventTrigger"/>.
/// </summary>
/// <remarks>
/// Instances are created by <see cref="StyleBuilder.EventTrigger(RoutedEvent, Action{EventTriggerBuilder}?)"/>
/// and <see cref="DataTemplateBuilder.EventTrigger(RoutedEvent, Action{EventTriggerBuilder}?)"/>.
/// </remarks>
public sealed class EventTriggerBuilder
{
    private readonly TriggerActionCollection actions;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventTriggerBuilder"/> class that writes to the trigger's action collection.
    /// </summary>
    /// <param name="actions">The collection that receives the trigger actions.</param>
    internal EventTriggerBuilder(TriggerActionCollection actions)
    {
        this.actions = actions;
    }

    /// <summary>
    /// Adds an action that runs when the routed event occurs.
    /// </summary>
    /// <param name="action">The trigger action to execute.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public EventTriggerBuilder Action(TriggerAction action)
    {
        actions.Add(action);
        return this;
    }

    /// <summary>
    /// Adds multiple actions that run when the routed event occurs.
    /// </summary>
    /// <param name="actionsToAdd">The trigger actions to execute.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public EventTriggerBuilder Actions(params TriggerAction[] actionsToAdd)
    {
        foreach (TriggerAction action in actionsToAdd)
        {
            actions.Add(action);
        }

        return this;
    }
}

/// <summary>
/// Configures a <see cref="MultiTrigger"/> by adding property conditions, setters, and enter/exit actions.
/// </summary>
/// <remarks>
/// Instances are created by <see cref="StyleBuilder.MultiTrigger(Action{MultiTriggerBuilder})"/>
/// and <see cref="DataTemplateBuilder.MultiTrigger(Action{MultiTriggerBuilder})"/>. All conditions must
/// be satisfied for the trigger's setters and actions to apply.
/// </remarks>
public sealed class MultiTriggerBuilder
{
    private readonly MultiTrigger trigger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MultiTriggerBuilder"/> class around a trigger instance.
    /// </summary>
    /// <param name="trigger">The multi-condition trigger to configure.</param>
    internal MultiTriggerBuilder(MultiTrigger trigger)
    {
        this.trigger = trigger;
    }

    /// <summary>
    /// Adds a condition that compares a dependency property to the specified value.
    /// </summary>
    /// <param name="property">The dependency property evaluated by the condition.</param>
    /// <param name="value">The value that satisfies the condition.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiTriggerBuilder Condition(DependencyProperty property, object? value)
    {
        trigger.Conditions.Add(new Condition(property, value));
        return this;
    }

    /// <summary>
    /// Adds a condition that compares a dependency property on a named element to the specified value.
    /// </summary>
    /// <param name="property">The dependency property evaluated by the condition.</param>
    /// <param name="value">The value that satisfies the condition.</param>
    /// <param name="sourceName">
    /// The name of the element whose property is evaluated, or <see langword="null"/> to use the styled element.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiTriggerBuilder Condition(DependencyProperty property, object? value, string? sourceName)
    {
        Condition condition = new(property, value);

        if (sourceName is not null)
        {
            condition.SourceName = sourceName;
        }

        trigger.Conditions.Add(condition);
        return this;
    }

    /// <summary>
    /// Adds a setter that assigns a value to the specified dependency property while all conditions are met.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiTriggerBuilder Setter(DependencyProperty property, object? value)
    {
        trigger.Setters.Add(new Setter(property, value));
        return this;
    }

    /// <summary>
    /// Adds a setter that assigns a value to a dependency property on a named template element while all conditions are met.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <param name="targetName">
    /// The name of the template element that receives the setter, or <see langword="null"/> to target the styled element itself.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiTriggerBuilder Setter(DependencyProperty property, object? value, string? targetName)
    {
        Setter setter = new(property, value);

        if (targetName is not null)
        {
            setter.TargetName = targetName;
        }

        trigger.Setters.Add(setter);
        return this;
    }

    /// <summary>
    /// Adds an action that runs when the trigger becomes active.
    /// </summary>
    /// <param name="action">The trigger action to execute on activation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiTriggerBuilder EnterAction(TriggerAction action)
    {
        trigger.EnterActions.Add(action);
        return this;
    }

    /// <summary>
    /// Adds an action that runs when the trigger becomes inactive.
    /// </summary>
    /// <param name="action">The trigger action to execute on deactivation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiTriggerBuilder ExitAction(TriggerAction action)
    {
        trigger.ExitActions.Add(action);
        return this;
    }
}

/// <summary>
/// Configures a <see cref="MultiDataTrigger"/> by adding binding conditions, setters, and enter/exit actions.
/// </summary>
/// <remarks>
/// Instances are created by <see cref="StyleBuilder.MultiDataTrigger(Action{MultiDataTriggerBuilder})"/>
/// and <see cref="DataTemplateBuilder.MultiDataTrigger(Action{MultiDataTriggerBuilder})"/>. All conditions must
/// be satisfied for the trigger's setters and actions to apply.
/// </remarks>
public sealed class MultiDataTriggerBuilder
{
    private readonly MultiDataTrigger trigger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MultiDataTriggerBuilder"/> class around a trigger instance.
    /// </summary>
    /// <param name="trigger">The multi-condition data trigger to configure.</param>
    internal MultiDataTriggerBuilder(MultiDataTrigger trigger)
    {
        this.trigger = trigger;
    }

    /// <summary>
    /// Adds a condition that compares the value produced by a binding to the specified value.
    /// </summary>
    /// <param name="binding">The binding whose value is evaluated by the condition.</param>
    /// <param name="value">The value that satisfies the condition.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiDataTriggerBuilder Condition(BindingBase binding, object? value)
    {
        trigger.Conditions.Add(new Condition(binding, value));
        return this;
    }

    /// <summary>
    /// Adds a condition that binds to the specified property path and compares the result to the specified value.
    /// </summary>
    /// <param name="path">The binding path relative to the element's data context.</param>
    /// <param name="value">The value that satisfies the condition.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiDataTriggerBuilder Condition(string path, object? value)
    {
        return Condition(new Binding(path), value);
    }

    /// <summary>
    /// Adds a setter that assigns a value to the specified dependency property while all conditions are met.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiDataTriggerBuilder Setter(DependencyProperty property, object? value)
    {
        trigger.Setters.Add(new Setter(property, value));
        return this;
    }

    /// <summary>
    /// Adds a setter that assigns a value to a dependency property on a named template element while all conditions are met.
    /// </summary>
    /// <param name="property">The dependency property to set.</param>
    /// <param name="value">The value to assign to the property.</param>
    /// <param name="targetName">
    /// The name of the template element that receives the setter, or <see langword="null"/> to target the styled element itself.
    /// </param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiDataTriggerBuilder Setter(DependencyProperty property, object? value, string? targetName)
    {
        Setter setter = new(property, value);

        if (targetName is not null)
        {
            setter.TargetName = targetName;
        }

        trigger.Setters.Add(setter);
        return this;
    }

    /// <summary>
    /// Adds an action that runs when the trigger becomes active.
    /// </summary>
    /// <param name="action">The trigger action to execute on activation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiDataTriggerBuilder EnterAction(TriggerAction action)
    {
        trigger.EnterActions.Add(action);
        return this;
    }

    /// <summary>
    /// Adds an action that runs when the trigger becomes inactive.
    /// </summary>
    /// <param name="action">The trigger action to execute on deactivation.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public MultiDataTriggerBuilder ExitAction(TriggerAction action)
    {
        trigger.ExitActions.Add(action);
        return this;
    }
}
