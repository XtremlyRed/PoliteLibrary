using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Polite;

/// <summary>
/// Represents a callback that receives perceived-change notifications.
/// </summary>
/// <param name="propertyName">
/// The name of the property that changed, or <see langword="null"/> when the source did not provide a property name.
/// </param>
public delegate void PerceivedChangedEventHandler(string? propertyName = null);

/// <summary>
/// Defines a source that raises a single notification when either itself or one of its monitored properties changes.
/// </summary>
public interface IPerceivableChanged
{
    /// <summary>
    /// Occurs when the source or one of its monitored properties is perceived to have changed.
    /// </summary>
    /// <remarks>
    /// The event arguments carry the changed property name when one is available. Subscribers can use this single event
    /// instead of combining collection-change and property-change notifications.
    /// </remarks>
    event PerceivedChangedEventHandler? PerceivedChanged;
}

/// <summary>
/// An <see cref="ObservableCollection{T}"/> that forwards item property changes and nested perceived-change
/// notifications through a single <see cref="PerceivedChanged"/> event.
/// </summary>
/// <typeparam name="T">
/// The type of items stored in the collection. Items implementing <see cref="INotifyPropertyChanged"/> are monitored
/// when property notifications are enabled.
/// </typeparam>
/// <remarks>
/// Collection mutations are reported with <see cref="nameof(Count)"/> as the property name. When
/// <c>enablePropertyNotify</c> is <see langword="true"/>, property changes from <see cref="INotifyPropertyChanged"/> items
/// are forwarded as well, unless the property name was excluded through <see cref="IgnoreProperty(string)"/>. Items that
/// implement <see cref="IPerceivableChanged"/> are always subscribed and their notifications are re-raised by this
/// collection.
/// </remarks>
public class PerceivableChangedCollection<T> : ObservableCollection<T>, IPerceivableChanged
{
    /// <summary>
    /// Stores the property names that are excluded from forwarded item property-change notifications.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly HashSet<string> ignoreNotifyMaps = [];

    /// <summary>
    /// Indicates whether <see cref="INotifyPropertyChanged.PropertyChanged"/> notifications from items are forwarded.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly bool enablePropertyNotify;

    /// <summary>
    /// Initializes a collection with the specified items and property-notification behavior.
    /// </summary>
    /// <param name="values">The initial items to add; <see langword="null"/> adds no items.</param>
    /// <param name="enablePropertyNotify">
    /// <see langword="true"/> to forward <see cref="INotifyPropertyChanged.PropertyChanged"/> notifications from items.
    /// </param>
    public PerceivableChangedCollection(IEnumerable<T> values, bool enablePropertyNotify = false)
        : this(enablePropertyNotify)
    {
        AddRange(values);
    }

    /// <summary>
    /// Initializes an empty collection with the specified property-notification behavior.
    /// </summary>
    /// <param name="enablePropertyNotify">
    /// <see langword="true"/> to forward <see cref="INotifyPropertyChanged.PropertyChanged"/> notifications from items.
    /// </param>
    public PerceivableChangedCollection(bool enablePropertyNotify = false)
        : base()
    {
        this.enablePropertyNotify = enablePropertyNotify;
    }

    /// <summary>
    /// Occurs when the collection changes or a monitored property on a contained item changes.
    /// </summary>
    /// <remarks>
    /// Handlers receive the changed property name when one is available. Collection mutations are reported with
    /// <see cref="nameof(Count)"/> as the property name.
    /// </remarks>
    public event PerceivedChangedEventHandler? PerceivedChanged;

    /// <summary>
    /// Adds the items produced by one or more sequences to the collection.
    /// </summary>
    /// <param name="datas">The sequences whose items are appended to the collection.</param>
    /// <remarks>
    /// The method adds items directly to the underlying list and raises a single reset collection-change notification when
    /// at least one item was added. A <see langword="null"/> sequence is ignored.
    /// </remarks>
    public void AddRange(params IEnumerable<T> datas)
    {
        if (datas is null)
        {
            return;
        }

        int counter = 0;

        if (datas is IList<T> list)
        {
            for (int i = 0, length = list.Count; i < length; i++)
            {
                counter++;
                base.Items.Add(list[i]);
            }
        }
        else if (datas is IReadOnlyList<T> readOnlyList)
        {
            for (int i = 0, length = readOnlyList.Count; i < length; i++)
            {
                counter++;
                base.Items.Add(readOnlyList[i]);
            }
        }
        else
        {
            foreach (T? item in datas)
            {
                counter++;
                base.Items.Add(item);
            }
        }

        if (counter > 0)
        {
            base.OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    /// <summary>
    /// Adds an array of items to the collection.
    /// </summary>
    /// <param name="datas">The items to add; a <see langword="null"/> or empty array adds nothing.</param>
    /// <remarks>
    /// This overload forwards the array to <see cref="AddRange(IEnumerable{T}[])"/> and exists so callers can pass items
    /// directly without constructing an enumerable wrapper.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddRange(params T[] datas)
    {
        AddRange((IEnumerable<T>)datas);
    }

    /// <summary>
    /// Raises the standard collection-change notification and then reports <see cref="Count"/> as a perceived change.
    /// </summary>
    /// <param name="e">The arguments describing the collection change.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnCollectionChanged(e);

        PerceivedChangedEventHandler? handler = PerceivedChanged;
        handler?.Invoke(nameof(Count));
    }

    /// <summary>
    /// Clears the collection after detaching change handlers from every item currently stored.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override void ClearItems()
    {
        for (int index = 0; index < Count; index++)
        {
            EventUnregister(this[index]);
        }

        base.ClearItems();
    }

    /// <summary>
    /// Inserts an item at the specified index and attaches the relevant change handlers.
    /// </summary>
    /// <param name="index">The zero-based index at which the item is inserted.</param>
    /// <param name="item">The item to insert.</param>
    /// <remarks>
    /// Existing subscriptions are removed before new ones are added, which prevents duplicate notifications when the same
    /// item is inserted more than once.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override void InsertItem(int index, T item)
    {
        EventRegister(item);

        base.InsertItem(index, item!);
    }

    /// <summary>
    /// Replaces the item at the specified index and transfers the relevant change handlers to the new item.
    /// </summary>
    /// <param name="index">The zero-based index of the item to replace.</param>
    /// <param name="item">The new item to store at <paramref name="index"/>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override void SetItem(int index, T item)
    {
        EventUnregister(this[index]);

        EventRegister(item);

        base.SetItem(index, item!);
    }

    /// <summary>
    /// Removes the item at the specified index after detaching its change handlers.
    /// </summary>
    /// <param name="index">The zero-based index of the item to remove.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override void RemoveItem(int index)
    {
        EventUnregister(this[index]);

        base.RemoveItem(index);
    }

    /// <summary>
    /// Forwards a nested perceived-change notification from a contained item.
    /// </summary>
    /// <param name="propertyName">The property name reported by the nested source.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void PerceivableChanged_PerceivedChanged(string? propertyName = null)
    {
        PerceivedChangedEventHandler? handler = PerceivedChanged;

        handler?.Invoke(propertyName!);
    }

    /// <summary>
    /// Handles <see cref="INotifyPropertyChanged.PropertyChanged"/> from a contained item and forwards it unless the
    /// property is ignored.
    /// </summary>
    /// <param name="sender">The item that raised the property change.</param>
    /// <param name="e">The arguments identifying the changed property.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RaiseCollectorItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (ignoreNotifyMaps.Count > 0 && ignoreNotifyMaps.Contains(e.PropertyName!))
        {
            return;
        }

        PerceivedChangedEventHandler? handler = PerceivedChanged;

        handler?.Invoke(e.PropertyName!);
    }

    /// <summary>
    /// Subscribes to the change notifications exposed by an item without creating duplicate subscriptions.
    /// </summary>
    /// <param name="item">The item whose notifications should be observed.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EventRegister(T item)
    {
        if (enablePropertyNotify && item is INotifyPropertyChanged notifyProperty)
        {
            notifyProperty.PropertyChanged -= RaiseCollectorItemPropertyChanged;
            notifyProperty.PropertyChanged += RaiseCollectorItemPropertyChanged;
        }

        if (item is IPerceivableChanged perceivableChanged)
        {
            perceivableChanged.PerceivedChanged -= PerceivableChanged_PerceivedChanged;
            perceivableChanged.PerceivedChanged += PerceivableChanged_PerceivedChanged;
        }
    }

    /// <summary>
    /// Unsubscribes from the change notifications previously observed for an item.
    /// </summary>
    /// <param name="item">The item whose notifications should no longer be observed.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EventUnregister(T item)
    {
        if (enablePropertyNotify && item is INotifyPropertyChanged notifyProperty)
        {
            notifyProperty.PropertyChanged -= RaiseCollectorItemPropertyChanged;
        }

        if (item is IPerceivableChanged perceivableChanged)
        {
            perceivableChanged.PerceivedChanged -= PerceivableChanged_PerceivedChanged;
        }
    }

    /// <summary>
    /// Adds a property name to the set of properties ignored by forwarded item notifications.
    /// </summary>
    /// <param name="propertyName">The property name to ignore; <see langword="null"/> is ignored.</param>
    /// <returns>The current collection instance to support fluent chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual PerceivableChangedCollection<T> IgnoreProperty(string propertyName)
    {
        if (propertyName is not null)
        {
            ignoreNotifyMaps.Add(propertyName);
        }

        return this;
    }

    /// <summary>
    /// Creates a token that attaches a handler to <see cref="PerceivedChanged"/> and manages its temporary detachment.
    /// </summary>
    /// <param name="perceivedChangedEventHandler">The handler to attach to this collection.</param>
    /// <returns>A token that controls the subscription lifetime.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="perceivedChangedEventHandler"/> is <see langword="null"/>.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public virtual PerceivedChangedEventHandlerToken GenerateEventHandlerToken(PerceivedChangedEventHandler perceivedChangedEventHandler)
    {
        _ = perceivedChangedEventHandler ?? throw new ArgumentNullException(nameof(perceivedChangedEventHandler));
        return new PerceivedChangedEventHandlerToken(this, perceivedChangedEventHandler);
    }
}

/// <summary>
/// Represents a disposable subscription to an <see cref="IPerceivableChanged"/> source that can temporarily detach its
/// handler.
/// </summary>
/// <remarks>
/// The token attaches the supplied handler when it is constructed. Calling <see cref="EventApply"/> detaches the handler,
/// and disposing the token attaches it again, which supports a scope-based temporary detachment.
/// </remarks>
public sealed class PerceivedChangedEventHandlerToken : IDisposable
{
    /// <summary>
    /// Stores the source whose <see cref="IPerceivableChanged.PerceivedChanged"/> event is managed by this token.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly IPerceivableChanged Collector;

    /// <summary>
    /// Stores the handler attached to and detached from the source.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly PerceivedChangedEventHandler perceivedChangedEventHandler;

    /// <summary>
    /// Initializes a token and immediately attaches the handler to the specified source.
    /// </summary>
    /// <param name="Collector">The source whose event is observed.</param>
    /// <param name="perceivedChangedEventHandler">The handler attached to the source.</param>
    internal PerceivedChangedEventHandlerToken(IPerceivableChanged Collector, PerceivedChangedEventHandler perceivedChangedEventHandler)
    {
        this.Collector = Collector;
        this.perceivedChangedEventHandler = perceivedChangedEventHandler;

        // Attach immediately so the token owns the subscription as soon as it is created.
        Collector.PerceivedChanged += this.perceivedChangedEventHandler;
    }

    /// <summary>
    /// Detaches the handler from the source and returns the token for fluent chaining.
    /// </summary>
    /// <returns>The current token instance.</returns>
    /// <remarks>
    /// The handler is removed twice to ensure it is fully detached even if it had been attached more than once.
    /// </remarks>
    public IDisposable EventApply()
    {
        for (int i = 0; i < 2; i++)
        {
            Collector.PerceivedChanged -= perceivedChangedEventHandler;
        }

        return this;
    }

    /// <summary>
    /// Re-attaches the handler to the source, pairing with <see cref="EventApply"/> to end a temporary detachment.
    /// </summary>
    void IDisposable.Dispose()
    {
        Collector.PerceivedChanged += perceivedChangedEventHandler;
    }
}
