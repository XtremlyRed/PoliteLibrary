using System.Windows;
using System.Windows.Data;
using Binding = System.Windows.Data.Binding;

namespace Polite.Wpf;

public sealed class StyleBuilder
{
    private readonly Style style;

    internal StyleBuilder(Style style)
    {
        this.style = style;
    }

    public Type? TargetType => style.TargetType;

    public StyleBuilder SetTargetType(Type targetType)
    {
        style.TargetType = targetType;
        return this;
    }

    public StyleBuilder SetTargetType<TTarget>()
    {
        return SetTargetType(typeof(TTarget));
    }

    public StyleBuilder BasedOn(Style? basedOn)
    {
        style.BasedOn = basedOn;
        return this;
    }

    public StyleBuilder BasedOn(StyleBuilder? basedOn)
    {
        style.BasedOn = basedOn?.Build();
        return this;
    }

    public StyleBuilder Setter(DependencyProperty property, object? value)
    {
        style.Setters.Add(new Setter(property, value));
        return this;
    }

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

    public StyleBuilder DataTrigger(string path, object? value, Action<TriggerBuilder>? configure = null)
    {
        return DataTrigger(new Binding(path), value, configure);
    }

    public StyleBuilder EventTrigger(RoutedEvent routedEvent, Action<EventTriggerBuilder>? configure = null)
    {
        EventTrigger trigger = new(routedEvent);
        configure?.Invoke(new EventTriggerBuilder(trigger.Actions));
        style.Triggers.Add(trigger);
        return this;
    }

    public StyleBuilder MultiTrigger(Action<MultiTriggerBuilder> configure)
    {
        MultiTrigger trigger = new();
        configure(new MultiTriggerBuilder(trigger));
        style.Triggers.Add(trigger);
        return this;
    }

    public StyleBuilder MultiDataTrigger(Action<MultiDataTriggerBuilder> configure)
    {
        MultiDataTrigger trigger = new();
        configure(new MultiDataTriggerBuilder(trigger));
        style.Triggers.Add(trigger);
        return this;
    }

    public StyleBuilder Resources(ResourceDictionaryBuilder resources)
    {
        style.Resources = DataTemplateBuilder.MergeResources(style.Resources, resources.Build());
        return this;
    }

    public StyleBuilder Resources(Func<ResourceDictionaryBuilder, ResourceDictionaryBuilder> configure)
    {
        ResourceDictionaryBuilder builder = new();
        return Resources(configure(builder));
    }

    public Style Build()
    {
        return style;
    }
}

public sealed class TriggerBuilder
{
    private readonly SetterBaseCollection setters;
    private readonly TriggerActionCollection enterActions;
    private readonly TriggerActionCollection exitActions;

    internal TriggerBuilder(SetterBaseCollection setters, TriggerActionCollection enterActions, TriggerActionCollection exitActions)
    {
        this.setters = setters;
        this.enterActions = enterActions;
        this.exitActions = exitActions;
    }

    public TriggerBuilder Setter(DependencyProperty property, object? value)
    {
        setters.Add(new Setter(property, value));
        return this;
    }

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

    public TriggerBuilder EnterAction(TriggerAction action)
    {
        enterActions.Add(action);
        return this;
    }

    public TriggerBuilder ExitAction(TriggerAction action)
    {
        exitActions.Add(action);
        return this;
    }

    public TriggerBuilder EnterActions(params TriggerAction[] actions)
    {
        foreach (TriggerAction action in actions)
        {
            enterActions.Add(action);
        }

        return this;
    }

    public TriggerBuilder ExitActions(params TriggerAction[] actions)
    {
        foreach (TriggerAction action in actions)
        {
            exitActions.Add(action);
        }

        return this;
    }
}

public sealed class EventTriggerBuilder
{
    private readonly TriggerActionCollection actions;

    internal EventTriggerBuilder(TriggerActionCollection actions)
    {
        this.actions = actions;
    }

    public EventTriggerBuilder Action(TriggerAction action)
    {
        actions.Add(action);
        return this;
    }

    public EventTriggerBuilder Actions(params TriggerAction[] actionsToAdd)
    {
        foreach (TriggerAction action in actionsToAdd)
        {
            actions.Add(action);
        }

        return this;
    }
}

public sealed class MultiTriggerBuilder
{
    private readonly MultiTrigger trigger;

    internal MultiTriggerBuilder(MultiTrigger trigger)
    {
        this.trigger = trigger;
    }

    public MultiTriggerBuilder Condition(DependencyProperty property, object? value)
    {
        trigger.Conditions.Add(new Condition(property, value));
        return this;
    }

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

    public MultiTriggerBuilder Setter(DependencyProperty property, object? value)
    {
        trigger.Setters.Add(new Setter(property, value));
        return this;
    }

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

    public MultiTriggerBuilder EnterAction(TriggerAction action)
    {
        trigger.EnterActions.Add(action);
        return this;
    }

    public MultiTriggerBuilder ExitAction(TriggerAction action)
    {
        trigger.ExitActions.Add(action);
        return this;
    }
}

public sealed class MultiDataTriggerBuilder
{
    private readonly MultiDataTrigger trigger;

    internal MultiDataTriggerBuilder(MultiDataTrigger trigger)
    {
        this.trigger = trigger;
    }

    public MultiDataTriggerBuilder Condition(BindingBase binding, object? value)
    {
        trigger.Conditions.Add(new Condition(binding, value));
        return this;
    }

    public MultiDataTriggerBuilder Condition(string path, object? value)
    {
        return Condition(new Binding(path), value);
    }

    public MultiDataTriggerBuilder Setter(DependencyProperty property, object? value)
    {
        trigger.Setters.Add(new Setter(property, value));
        return this;
    }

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

    public MultiDataTriggerBuilder EnterAction(TriggerAction action)
    {
        trigger.EnterActions.Add(action);
        return this;
    }

    public MultiDataTriggerBuilder ExitAction(TriggerAction action)
    {
        trigger.ExitActions.Add(action);
        return this;
    }
}
