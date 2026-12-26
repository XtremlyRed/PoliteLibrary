using System.Windows;
using System.Windows.Media;

namespace Polite.Wpf;

/// <summary>
/// Provides extension methods for appending and locating transforms by type within the
/// <see cref="UIElement.RenderTransform"/> of a <see cref="FrameworkElement"/>.
/// </summary>
/// <remarks>
/// The <c>TryAppend</c> overloads ensure that <see cref="UIElement.RenderTransform"/> is a
/// <see cref="TransformGroup"/>: an existing non-group transform is wrapped in a new group so that additional
/// transforms can be appended without losing the original one. The <c>TryIndex</c> method inspects an existing group
/// without modifying it. All methods inspect only the direct children of the group.
/// </remarks>
public static class VisualTransformExtensions
{
    /// <summary>
    /// Appends a newly created <typeparamref name="T"/> transform to the element's
    /// <see cref="UIElement.RenderTransform"/>, or returns the index of an existing one.
    /// </summary>
    /// <typeparam name="T">The transform type to append. Must have a public parameterless constructor.</typeparam>
    /// <param name="element">The element whose <see cref="UIElement.RenderTransform"/> is updated.</param>
    /// <param name="index">
    /// When this method returns, contains the zero-based index of the existing or newly appended
    /// <typeparamref name="T"/> transform.
    /// </param>
    /// <returns>
    /// Always <see langword="true"/>; a matching transform already exists or the new instance is appended.
    /// </returns>
    /// <remarks>
    /// A new <typeparamref name="T"/> instance is created before the overload accepting a transform instance is
    /// called, so an instance is allocated even when a transform of the same type already exists.
    /// </remarks>
    public static bool TryAppend<T>(this FrameworkElement element, out int index)
        where T : Transform, new()
    {
        return TryAppend<T>(element, new T(), out index);
    }

    /// <summary>
    /// Appends a transform created by the specified factory to the element's
    /// <see cref="UIElement.RenderTransform"/>, or returns the index of an existing transform assignable to
    /// <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The transform type to append.</typeparam>
    /// <param name="element">The element whose <see cref="UIElement.RenderTransform"/> is updated.</param>
    /// <param name="transformFunc">
    /// The factory invoked to create the transform instance. It is called before the append operation, even when a
    /// matching transform already exists.
    /// </param>
    /// <param name="index">
    /// When this method returns, contains the zero-based index of the existing or newly appended
    /// <typeparamref name="T"/> transform.
    /// </param>
    /// <returns>
    /// Always <see langword="true"/>; a matching transform already exists or the created instance is appended.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="transformFunc"/> is <see langword="null"/> and its result is invoked.
    /// </exception>
    public static bool TryAppend<T>(this FrameworkElement element, Func<T> transformFunc, out int index)
        where T : Transform
    {
        return TryAppend<T>(element, transformFunc(), out index);
    }

    /// <summary>
    /// Ensures that the element's <see cref="UIElement.RenderTransform"/> is a <see cref="TransformGroup"/> containing
    /// a transform assignable to <typeparamref name="T"/>, appending <paramref name="transform"/> when needed.
    /// </summary>
    /// <typeparam name="T">The transform type to locate or append.</typeparam>
    /// <param name="element">The element whose <see cref="UIElement.RenderTransform"/> is updated.</param>
    /// <param name="transform">
    /// The transform instance appended when no direct child assignable to <typeparamref name="T"/> exists. When a
    /// matching child already exists, this instance is not added.
    /// </param>
    /// <param name="index">
    /// When this method returns, contains the zero-based index of the existing or newly appended
    /// <typeparamref name="T"/> transform.
    /// </param>
    /// <returns>Always <see langword="true"/>.</returns>
    /// <remarks>
    /// If <see cref="UIElement.RenderTransform"/> is not a <see cref="TransformGroup"/>, a new group is created and the
    /// existing transform (if any) is moved into it before the new group is assigned to
    /// <see cref="UIElement.RenderTransform"/>. The search and append operate on the group's direct children, and the
    /// new transform is appended at the end so that it is applied after existing transforms.
    /// </remarks>
    public static bool TryAppend<T>(this FrameworkElement element, T transform, out int index)
        where T : Transform
    {
        if (element.RenderTransform is not TransformGroup transformGroup)
        {
            transformGroup = new TransformGroup();

            if (element.RenderTransform is not null)
            {
                transformGroup.Children.Add(element.RenderTransform);
            }

            element.RenderTransform = transformGroup;
        }

        for (int i = 0, length = transformGroup.Children.Count; i < length; i++)
        {
            if (transformGroup.Children[i] is T)
            {
                index = i;

                return true;
            }
        }

        index = transformGroup.Children.Count;

        transformGroup.Children.Add(transform);

        return true;
    }

    /// <summary>
    /// Searches the element's <see cref="UIElement.RenderTransform"/> for the first direct child transform assignable
    /// to <typeparamref name="T"/> and returns its zero-based index.
    /// </summary>
    /// <typeparam name="T">The transform type to search for.</typeparam>
    /// <param name="element">The element whose <see cref="UIElement.RenderTransform"/> is inspected.</param>
    /// <param name="index">
    /// When this method returns, contains the zero-based index of the first matching child, or <c>-1</c> when no
    /// matching child exists.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if a child assignable to <typeparamref name="T"/> was found; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <see cref="UIElement.RenderTransform"/> is <see langword="null"/> or is not a
    /// <see cref="TransformGroup"/>.
    /// </exception>
    /// <remarks>
    /// Matching uses <c>is T</c>, so derived transform types also match. Only direct children of the
    /// <see cref="TransformGroup"/> are searched; nested groups are not traversed.
    /// </remarks>
    public static bool TryIndex<T>(this FrameworkElement element, out int index)
    {
        if (element.RenderTransform is not TransformGroup transformGroup)
        {
            throw new ArgumentException("invalid transfrom collection");
        }
        for (int i = 0, length = transformGroup.Children.Count; i < length; i++)
        {
            if (transformGroup.Children[i] is T)
            {
                index = i;

                return true;
            }
        }

        index = -1;
        return false;
    }
}
