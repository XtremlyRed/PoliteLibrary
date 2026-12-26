using System.Windows.Media;

namespace Polite.Wpf;

/// <summary>
/// Provides extension methods for <see cref="TransformGroup"/> that locate and conditionally add child transforms by
/// type.
/// </summary>
/// <remarks>
/// All methods operate on the direct children of the group's <see cref="TransformGroup.Children"/> collection; nested
/// <see cref="TransformGroup"/> instances are not searched recursively.
/// </remarks>
public static class TransformGroupExtensions
{
    /// <summary>
    /// Searches the direct children of the specified <see cref="TransformGroup"/> for the first transform assignable
    /// to <typeparamref name="T"/> and returns its zero-based index.
    /// </summary>
    /// <typeparam name="T">The transform type to search for.</typeparam>
    /// <param name="transformCollection">The transform group whose children are searched.</param>
    /// <param name="index">
    /// When this method returns, contains the zero-based index of the first matching child, or <c>-1</c> when no
    /// matching child exists.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if a child assignable to <typeparamref name="T"/> was found; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Matching uses <c>is T</c>, so derived transform types also match. If several children match, only the index of
    /// the first one in the collection is returned.
    /// </remarks>
    public static bool TryIndexOf<T>(this TransformGroup transformCollection, out int index)
        where T : Transform
    {
        for (int i = 0; i < transformCollection.Children.Count; i++)
        {
            if (transformCollection.Children[i] is T)
            {
                index = i;
                return true;
            }
        }
        index = -1;

        return false;
    }

    /// <summary>
    /// Adds a new <typeparamref name="T"/> transform to the specified <see cref="TransformGroup"/> unless a transform
    /// assignable to <typeparamref name="T"/> is already present among its direct children.
    /// </summary>
    /// <typeparam name="T">
    /// The transform type to add. Must derive from <see cref="Transform"/> and provide a public parameterless
    /// constructor.
    /// </typeparam>
    /// <param name="transformCollection">The transform group to which the new transform is appended.</param>
    /// <returns>
    /// <see langword="true"/> if a new <typeparamref name="T"/> instance was created and appended; otherwise,
    /// <see langword="false"/> when a matching child already exists.
    /// </returns>
    /// <remarks>
    /// The check uses <c>is T</c>, so an existing derived transform also prevents another instance from being added.
    /// The new transform is appended to the end of <see cref="TransformGroup.Children"/>, meaning it is applied after
    /// the existing transforms.
    /// </remarks>
    public static bool TryAdd<T>(this TransformGroup transformCollection)
        where T : Transform, new()
    {
        for (int i = 0; i < transformCollection.Children.Count; i++)
        {
            if (transformCollection.Children[i] is T)
            {
                return false;
            }
        }

        transformCollection.Children.Add(new T());

        return true;
    }
}
