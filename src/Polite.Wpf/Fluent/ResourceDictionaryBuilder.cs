using System.Windows;

namespace Polite.Wpf;

/// <summary>
/// Provides a fluent API for building a WPF <see cref="ResourceDictionary"/>.
/// </summary>
/// <remarks>
/// The builder mutates a single underlying dictionary and returns itself from each operation so calls can
/// be chained. <see cref="Build"/> returns that same dictionary instance rather than a copy; changes made
/// to the returned dictionary are therefore visible to subsequent builds and to elements that already
/// received it.
/// </remarks>
public sealed class ResourceDictionaryBuilder
{
    private readonly ResourceDictionary resources = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ResourceDictionaryBuilder"/> class.
    /// </summary>
    /// <remarks>
    /// Use <see cref="FluentWpf.Resources"/> to obtain a builder from application code.
    /// </remarks>
    internal ResourceDictionaryBuilder()
    {
    }

    /// <summary>
    /// Gets the number of resources directly defined in the underlying dictionary.
    /// </summary>
    /// <remarks>
    /// Resources contributed by merged dictionaries are not included in this count.
    /// </remarks>
    public int Count => resources.Count;

    /// <summary>
    /// Adds a resource to the underlying dictionary using an object key.
    /// </summary>
    /// <param name="key">The key that identifies the resource.</param>
    /// <param name="value">The resource value to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Add(object key, object? value)
    {
        resources.Add(key, value!);
        return this;
    }

    /// <summary>
    /// Adds a resource to the underlying dictionary using a string key.
    /// </summary>
    /// <param name="key">The string key that identifies the resource.</param>
    /// <param name="value">The resource value to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Add(string key, object? value)
    {
        return Add((object)key, value);
    }

    /// <summary>
    /// Builds a style and adds it to the underlying dictionary under the specified string key.
    /// </summary>
    /// <param name="key">The string key that identifies the style resource.</param>
    /// <param name="style">The builder that produces the style to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Add(string key, StyleBuilder style)
    {
        return Add((object)key, style.Build());
    }

    /// <summary>
    /// Builds a style and adds it to the underlying dictionary under the specified object key.
    /// </summary>
    /// <param name="key">The key that identifies the style resource.</param>
    /// <param name="style">The builder that produces the style to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Add(object key, StyleBuilder style)
    {
        return Add(key, style.Build());
    }

    /// <summary>
    /// Builds a data template and adds it to the underlying dictionary under the specified string key.
    /// </summary>
    /// <param name="key">The string key that identifies the data template resource.</param>
    /// <param name="template">The builder that produces the data template to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Add(string key, DataTemplateBuilder template)
    {
        return Add((object)key, template.Build());
    }

    /// <summary>
    /// Builds a data template and adds it to the underlying dictionary under the specified object key.
    /// </summary>
    /// <param name="key">The key that identifies the data template resource.</param>
    /// <param name="template">The builder that produces the data template to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Add(object key, DataTemplateBuilder template)
    {
        return Add(key, template.Build());
    }

    /// <summary>
    /// Builds a style and adds it as an implicit style keyed by its target type.
    /// </summary>
    /// <param name="style">The builder that produces the style to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <paramref name="style"/> does not have a target type.
    /// </exception>
    public ResourceDictionaryBuilder Add(StyleBuilder style)
    {
        if (style.TargetType is null)
        {
            throw new InvalidOperationException("A style added without an explicit key must have a target type.");
        }

        return Add(style.TargetType, style.Build());
    }

    /// <summary>
    /// Builds a data template and adds it as an implicit data template keyed by its data type.
    /// </summary>
    /// <param name="template">The builder that produces the data template to add.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <paramref name="template"/> does not have a data type.
    /// </exception>
    public ResourceDictionaryBuilder Add(DataTemplateBuilder template)
    {
        if (template.DataType is null)
        {
            throw new InvalidOperationException("A data template added without an explicit key must have a data type.");
        }

        return Add(template.DataType, template.Build());
    }

    /// <summary>
    /// Adds an existing resource dictionary to the underlying dictionary's merged dictionaries.
    /// </summary>
    /// <param name="dictionary">The resource dictionary to merge.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder MergedDictionary(ResourceDictionary dictionary)
    {
        resources.MergedDictionaries.Add(dictionary);
        return this;
    }

    /// <summary>
    /// Builds another resource dictionary builder and adds its dictionary to the merged dictionaries.
    /// </summary>
    /// <param name="dictionary">The builder that produces the resource dictionary to merge.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder MergedDictionary(ResourceDictionaryBuilder dictionary)
    {
        return MergedDictionary(dictionary.Build());
    }

    /// <summary>
    /// Creates a resource dictionary with the specified source URI and adds it to the merged dictionaries.
    /// </summary>
    /// <param name="source">The URI that identifies the resource dictionary to load.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder MergedDictionary(Uri source)
    {
        resources.MergedDictionaries.Add(new ResourceDictionary { Source = source });
        return this;
    }

    /// <summary>
    /// Creates a resource dictionary from the specified source string and adds it to the merged dictionaries.
    /// </summary>
    /// <param name="source">A relative or absolute URI string that identifies the resource dictionary to load.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder MergedDictionary(string source)
    {
        return MergedDictionary(new Uri(source, UriKind.RelativeOrAbsolute));
    }

    /// <summary>
    /// Removes the resource with the specified key from the underlying dictionary.
    /// </summary>
    /// <param name="key">The key of the resource to remove.</param>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Remove(object key)
    {
        resources.Remove(key);
        return this;
    }

    /// <summary>
    /// Removes all resources directly defined in the underlying dictionary.
    /// </summary>
    /// <returns>The same builder instance for fluent chaining.</returns>
    public ResourceDictionaryBuilder Clear()
    {
        resources.Clear();
        return this;
    }

    /// <summary>
    /// Returns the underlying <see cref="ResourceDictionary"/> instance.
    /// </summary>
    /// <returns>The dictionary populated by this builder.</returns>
    /// <remarks>
    /// The returned instance is the builder's live dictionary, not a snapshot or copy.
    /// </remarks>
    public ResourceDictionary Build()
    {
        return resources;
    }
}
