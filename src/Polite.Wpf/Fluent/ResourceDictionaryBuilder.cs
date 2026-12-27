using System.Windows;

namespace Polite.Wpf;

public sealed class ResourceDictionaryBuilder
{
    private readonly ResourceDictionary resources = new();

    internal ResourceDictionaryBuilder()
    {
    }

    public int Count => resources.Count;

    public ResourceDictionaryBuilder Add(object key, object? value)
    {
        resources.Add(key, value!);
        return this;
    }

    public ResourceDictionaryBuilder Add(string key, object? value)
    {
        return Add((object)key, value);
    }

    public ResourceDictionaryBuilder Add(string key, StyleBuilder style)
    {
        return Add((object)key, style.Build());
    }

    public ResourceDictionaryBuilder Add(object key, StyleBuilder style)
    {
        return Add(key, style.Build());
    }

    public ResourceDictionaryBuilder Add(string key, DataTemplateBuilder template)
    {
        return Add((object)key, template.Build());
    }

    public ResourceDictionaryBuilder Add(object key, DataTemplateBuilder template)
    {
        return Add(key, template.Build());
    }

    public ResourceDictionaryBuilder Add(StyleBuilder style)
    {
        if (style.TargetType is null)
        {
            throw new InvalidOperationException("A style added without an explicit key must have a target type.");
        }

        return Add(style.TargetType, style.Build());
    }

    public ResourceDictionaryBuilder Add(DataTemplateBuilder template)
    {
        if (template.DataType is null)
        {
            throw new InvalidOperationException("A data template added without an explicit key must have a data type.");
        }

        return Add(template.DataType, template.Build());
    }

    public ResourceDictionaryBuilder MergedDictionary(ResourceDictionary dictionary)
    {
        resources.MergedDictionaries.Add(dictionary);
        return this;
    }

    public ResourceDictionaryBuilder MergedDictionary(ResourceDictionaryBuilder dictionary)
    {
        return MergedDictionary(dictionary.Build());
    }

    public ResourceDictionaryBuilder MergedDictionary(Uri source)
    {
        resources.MergedDictionaries.Add(new ResourceDictionary { Source = source });
        return this;
    }

    public ResourceDictionaryBuilder MergedDictionary(string source)
    {
        return MergedDictionary(new Uri(source, UriKind.RelativeOrAbsolute));
    }

    public ResourceDictionaryBuilder Remove(object key)
    {
        resources.Remove(key);
        return this;
    }

    public ResourceDictionaryBuilder Clear()
    {
        resources.Clear();
        return this;
    }

    public ResourceDictionary Build()
    {
        return resources;
    }
}
