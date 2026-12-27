using System.Diagnostics;

namespace Polite;

/// <summary>
/// Represents a weakly typed reference to an object of type <typeparamref name="T"/> and provides strongly typed
/// access to the referenced object.
/// </summary>
/// <typeparam name="T">The type of the referenced object. Must be a reference type.</typeparam>
/// <remarks>
/// <para>
/// This type is a lightweight wrapper around <see cref="WeakReference{T}"/>. The referenced object can be reclaimed
/// by the garbage collector whenever no other strong references to it remain, which makes this type useful for caches,
/// event subscriptions, and other scenarios where holding a strong reference would extend the object's lifetime
/// unnecessarily.
/// </para>
/// <para>
/// Because <see cref="Weak{T}"/> is a <see langword="readonly struct"/>, it is a value type. Copying an instance
/// copies the reference to the underlying <see cref="WeakReference{T}"/>, so all copies observe the same target
/// object and changes made through the <see cref="Target"/> setter are visible through every copy.
/// </para>
/// <para>
/// A default-initialized instance (<c>default(Weak&lt;T&gt;)</c>) does not have an underlying
/// <see cref="WeakReference{T}"/> and must be created through the <see cref="Weak{T}(T)"/> constructor or an
/// implicit conversion before the non-generic <see cref="TryGetTarget(out T)"/> method is called. The generic
/// <see cref="TryGetTarget{Target}(out Target)"/> overload, the <see cref="Target"/> property, and the implicit
/// conversions treat an uninitialized instance as having no target: they report <see langword="false"/> or
/// <see langword="null"/>, or do nothing when the target is set, instead of throwing.
/// </para>
/// <para>
/// The type can be converted implicitly from <typeparamref name="T"/> to create a new weak reference, and from
/// <see cref="Weak{T}"/> to <typeparamref name="T"/> to resolve the current target.
/// </para>
/// </remarks>
public readonly struct Weak<T>
    where T : class
{
    /// <summary>
    /// Stores the underlying weak reference that holds the weakly referenced target object.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly WeakReference<T> weakReference;

    /// <summary>
    /// Initializes a new instance of the <see cref="Weak{T}"/> struct that weakly references the specified target.
    /// </summary>
    /// <param name="target">The object to reference weakly.</param>
    /// <remarks>
    /// The constructor does not keep <paramref name="target"/> alive; once all strong references to it are gone, the
    /// object may be collected and the weak reference will no longer resolve to it.
    /// </remarks>
    public Weak(T target)
    {
        weakReference = new WeakReference<T>(target);
    }

    /// <summary>
    /// Attempts to retrieve the referenced target object.
    /// </summary>
    /// <param name="target">
    /// When this method returns, contains the referenced object if it is still alive; otherwise <see langword="null"/>.
    /// This parameter is passed uninitialized.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the referenced object is still alive and was retrieved; otherwise
    /// <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// The retrieval is atomic with respect to garbage collection, so a returned target is guaranteed to be alive for
    /// the duration of the call.
    /// </remarks>
    public bool TryGetTarget(out T target)
    {
        return weakReference.TryGetTarget(out target!);
    }

    /// <summary>
    /// Attempts to retrieve the referenced target object and cast it to the specified type.
    /// </summary>
    /// <typeparam name="Target">
    /// The type to which the referenced object is cast. This can be the target type itself, a base class, an interface
    /// implemented by the target, or any other type that is compatible with the referenced object.
    /// </typeparam>
    /// <param name="target">
    /// When this method returns, contains the referenced object cast to <typeparamref name="Target"/> if it is alive
    /// and compatible with <typeparamref name="Target"/>; otherwise <see langword="default"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the referenced object is alive and can be cast to <typeparamref name="Target"/>;
    /// otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This overload is convenient when the weak reference is stored with a general type (for example
    /// <see cref="object"/>) and the caller wants to access a more specific type without an additional explicit cast.
    /// </para>
    /// <para>
    /// If the instance is default-initialized (has no underlying <see cref="WeakReference{T}"/>), or if the target is
    /// no longer alive, the method returns <see langword="false"/> and sets
    /// <paramref name="target"/> to <see langword="default"/>.
    /// </para>
    /// </remarks>
    public bool TryGetTarget<Target>(out Target target)
    {
        if (weakReference is not null && weakReference.TryGetTarget(out T? temp) && temp is Target casted)
        {
            target = casted;
            return true;
        }
        target = default!;
        return false;
    }

    /// <summary>
    /// Gets or sets the referenced target object.
    /// </summary>
    /// <value>
    /// The referenced object if it is still alive; otherwise <see langword="null"/>.
    /// </value>
    /// <remarks>
    /// <para>
    /// The getter returns <see langword="null"/> when the target has already been collected or when the instance is
    /// default-initialized. The setter replaces the weakly referenced object, allowing an existing
    /// <see cref="Weak{T}"/> instance to be retargeted without allocating a new wrapper; the new target is still held
    /// only weakly.
    /// </para>
    /// <para>
    /// Setting the property on a default-initialized instance does nothing because there is no underlying
    /// <see cref="WeakReference{T}"/> to update.
    /// </para>
    /// </remarks>
    public T? Target
    {
        get => weakReference is not null && weakReference.TryGetTarget(out T? target) ? target : null;
        set => weakReference?.SetTarget(value!);
    }

    /// <summary>
    /// Creates a new <see cref="Weak{T}"/> instance that weakly references the specified target.
    /// </summary>
    /// <param name="target">The object to reference weakly.</param>
    /// <returns>A new <see cref="Weak{T}"/> instance that references <paramref name="target"/>.</returns>
    /// <remarks>
    /// This conversion is equivalent to calling the <see cref="Weak{T}(T)"/> constructor. The target is held only
    /// weakly and is not kept alive by the returned instance.
    /// </remarks>
    public static implicit operator Weak<T>(T target)
    {
        return new(target);
    }

    /// <summary>
    /// Resolves the weakly referenced target object.
    /// </summary>
    /// <param name="weak">The weak reference to resolve.</param>
    /// <returns>
    /// The referenced object if it is still alive; otherwise <see langword="null"/>.
    /// </returns>
    /// <remarks>
    /// This conversion is equivalent to reading the <see cref="Target"/> property. It returns <see langword="null"/>
    /// when the target has been collected or when <paramref name="weak"/> is default-initialized, so callers should
    /// verify the result before using it.
    /// </remarks>
    public static implicit operator T(Weak<T> weak)
    {
        return weak.Target!;
    }
}
