using System.Windows;
using System.Windows.Data;
using Binding = System.Windows.Data.Binding;

namespace Polite.Wpf;

public sealed class DataTemplateBuilder
{
    private readonly DataTemplate template;

    internal DataTemplateBuilder(DataTemplate template)
    {
        this.template = template;
    }

    public object? DataType => template.DataType;

    public DataTemplateBuilder SetDataType(Type dataType)
    {
        template.DataType = dataType;
        return this;
    }

    public DataTemplateBuilder SetDataType<TData>()
    {
        return SetDataType(typeof(TData));
    }

    public DataTemplateBuilder Root<TElement>(Action<TemplateElementBuilder>? configure = null)
        where TElement : FrameworkElement
    {
        return Root(typeof(TElement), configure);
    }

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

    public DataTemplateBuilder Resources(ResourceDictionaryBuilder resources)
    {
        template.Resources = MergeResources(template.Resources, resources.Build());
        return this;
    }

    public DataTemplateBuilder Resources(Func<ResourceDictionaryBuilder, ResourceDictionaryBuilder> configure)
    {
        ResourceDictionaryBuilder builder = new();
        return Resources(configure(builder));
    }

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

    public DataTemplateBuilder DataTrigger(string path, object? value, Action<TriggerBuilder>? configure = null)
    {
        return DataTrigger(new Binding(path), value, configure);
    }

    public DataTemplateBuilder EventTrigger(RoutedEvent routedEvent, Action<EventTriggerBuilder>? configure = null)
    {
        EventTrigger trigger = new(routedEvent);
        configure?.Invoke(new EventTriggerBuilder(trigger.Actions));
        template.Triggers.Add(trigger);
        return this;
    }

    public DataTemplateBuilder MultiTrigger(Action<MultiTriggerBuilder> configure)
    {
        MultiTrigger trigger = new();
        configure(new MultiTriggerBuilder(trigger));
        template.Triggers.Add(trigger);
        return this;
    }

    public DataTemplateBuilder MultiDataTrigger(Action<MultiDataTriggerBuilder> configure)
    {
        MultiDataTrigger trigger = new();
        configure(new MultiDataTriggerBuilder(trigger));
        template.Triggers.Add(trigger);
        return this;
    }

    public DataTemplate Build()
    {
        if (template.VisualTree is null)
        {
            throw new InvalidOperationException("A data template requires a root element. Call Root before Build.");
        }

        return template;
    }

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

public sealed class TemplateElementBuilder
{
    private readonly FrameworkElementFactory factory;

    internal TemplateElementBuilder(FrameworkElementFactory factory)
    {
        this.factory = factory;
    }

    public TemplateElementBuilder Name(string name)
    {
        factory.Name = name;
        factory.SetValue(FrameworkElement.NameProperty, name);
        return this;
    }

    public TemplateElementBuilder Text(string text)
    {
        factory.Text = text;
        return this;
    }

    public TemplateElementBuilder SetValue(DependencyProperty property, object? value)
    {
        factory.SetValue(property, value);
        return this;
    }

    public TemplateElementBuilder SetBinding(DependencyProperty property, BindingBase binding)
    {
        factory.SetBinding(property, binding);
        return this;
    }

    public TemplateElementBuilder SetBinding(DependencyProperty property, string path, Action<Binding>? configure = null)
    {
        Binding binding = new(path);
        configure?.Invoke(binding);
        return SetBinding(property, binding);
    }

    public TemplateElementBuilder SetResourceReference(DependencyProperty property, object key)
    {
        factory.SetResourceReference(property, key);
        return this;
    }

    public TemplateElementBuilder AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo = false)
    {
        factory.AddHandler(routedEvent, handler, handledEventsToo);
        return this;
    }

    public TemplateElementBuilder Child<TElement>(Action<TemplateElementBuilder>? configure = null)
        where TElement : FrameworkElement
    {
        return Child(typeof(TElement), configure);
    }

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
