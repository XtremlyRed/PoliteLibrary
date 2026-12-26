using System.Collections.Concurrent;
using System.Diagnostics;

namespace Polite;

/// <summary>
/// Manages synchronous and asynchronous events by event data type, creating event instances on demand in a
/// thread-safe manner.
/// </summary>
public class EventManager : IEventManager
{
    /// <summary>
    /// Stores asynchronous event instances keyed by event data type. Hidden from the debugger.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly ConcurrentDictionary<Type, object> asyncEvents = new();

    /// <summary>
    /// Stores synchronous event instances keyed by event data type. Hidden from the debugger.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly ConcurrentDictionary<Type, object> syncEvents = new();

    /// <summary>
    /// Gets the asynchronous event for <typeparamref name="T"/>, creating it if it does not already exist.
    /// </summary>
    /// <typeparam name="T">The event data type identifying the asynchronous event.</typeparam>
    /// <returns>The shared asynchronous event for <typeparamref name="T"/>.</returns>
    public IAsyncEvent<T> GetAsyncEvent<T>()
    {
        return (IAsyncEvent<T>)asyncEvents.GetOrAdd(typeof(T), _ => new AsyncEvent<T>());
    }

    /// <summary>
    /// Gets the synchronous event for <typeparamref name="T"/>, creating it if it does not already exist.
    /// </summary>
    /// <typeparam name="T">The event data type identifying the synchronous event.</typeparam>
    /// <returns>The shared synchronous event for <typeparamref name="T"/>.</returns>
    public IEvent<T> GetEvent<T>()
    {
        return (IEvent<T>)syncEvents.GetOrAdd(typeof(T), _ => new Event<T>());
    }
}

/// <summary>
/// Implements synchronous event publishing and subscription for a specific event data type across named channels.
/// </summary>
/// <typeparam name="T">The event data type published and subscribed through this event.</typeparam>
public class Event<T> : IEvent<T>
{
    /// <summary>
    /// Stores subscription snapshots for the common channel and named channels. Hidden from the debugger.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly SubscriptionStore<Subscription<T>> subscriptions = new();

    /// <summary>
    /// Publishes <paramref name="event"/> to the common channel.
    /// </summary>
    /// <param name="event">The event data to publish.</param>
    public void Publish(T @event)
    {
        PublishCore(null, @event);
    }

    /// <summary>
    /// Publishes <paramref name="event"/> to <paramref name="channel"/> and invokes all subscriptions registered
    /// for that channel.
    /// </summary>
    /// <param name="channel">The channel that receives the event.</param>
    /// <param name="event">The event data delivered to subscribers.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="channel"/> is <see langword="null"/>.</exception>
    public void Publish(string channel, T @event)
    {
        _ = channel ?? throw new ArgumentNullException(nameof(channel));
        PublishCore(channel, @event);
    }

    private void PublishCore(string? channel, T value)
    {
        Subscription<T>[] snapshot = subscriptions.Snapshot(channel);
        for (int i = snapshot.Length - 1; i >= 0; i--)
        {
            snapshot[i].Invoke(value);
        }
    }

    /// <summary>
    /// Subscribes <paramref name="subscribe"/> to the common channel with the specified thread policy.
    /// </summary>
    /// <param name="subscribe">The callback invoked when the event is published.</param>
    /// <param name="threadPolicy">Determines the thread context in which <paramref name="subscribe"/> runs.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    public IUnsubscrible Subscribe(Action<T> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current)
    {
        return SubscribeCore(null, subscribe, threadPolicy);
    }

    /// <summary>
    /// Subscribes <paramref name="subscribe"/> to the specified channel with the given thread policy.
    /// </summary>
    /// <param name="channel">The channel whose publications are observed.</param>
    /// <param name="subscribe">The callback invoked when an event is published on <paramref name="channel"/>.</param>
    /// <param name="threadPolicy">Determines the thread context in which <paramref name="subscribe"/> runs.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="channel"/> is <see langword="null"/>.</exception>
    public IUnsubscrible Subscribe(string channel, Action<T> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current)
    {
        _ = channel ?? throw new ArgumentNullException(nameof(channel));
        return SubscribeCore(channel, subscribe, threadPolicy);
    }

    private IUnsubscrible SubscribeCore(string? channel, Action<T> subscribe, EventThreadPolicy threadPolicy)
    {
        _ = subscribe ?? throw new ArgumentNullException(nameof(subscribe));
        EventPolicy.Validate(threadPolicy);
        return subscriptions.Add(channel, new Subscription<T>(subscribe, threadPolicy, SynchronizationContext.Current));
    }

    /// <summary>
    /// Represents a synchronous subscription along with its execution policy and captured synchronization context.
    /// </summary>
    /// <typeparam name="TE">The event data type passed to the subscription callback.</typeparam>
    /// <param name="Subscribe">The callback invoked when the event is published.</param>
    /// <param name="ThreadPolicy">The policy controlling how <paramref name="Subscribe"/> is dispatched.</param>
    /// <param name="Context">The synchronization context captured at subscription time, when available.</param>
    private record Subscription<TE>(Action<TE> Subscribe, EventThreadPolicy ThreadPolicy, SynchronizationContext? Context)
    {
        /// <summary>
        /// Dispatches the subscription callback according to <see cref="ThreadPolicy"/>.
        /// </summary>
        /// <param name="parameter">The event data passed to the callback.</param>
        public void Invoke(TE parameter)
        {
            switch (ThreadPolicy)
            {
                case EventThreadPolicy.Current:
                    if (Context is null)
                    {
                        Subscribe(parameter);
                    }
                    else
                    {
                        Context.Post((_) => Subscribe(parameter), null);
                    }
                    break;
                case EventThreadPolicy.PublishThread:
                    Subscribe(parameter);
                    break;
                case EventThreadPolicy.NewThread:
                    if (!ThreadPool.QueueUserWorkItem(_ => Subscribe(parameter)))
                    {
                        throw new InvalidOperationException("Unable to queue the event callback.");
                    }

                    break;
            }
        }
    }
}

/// <summary>
/// Implements asynchronous event publishing and subscription for a specific event data type across named channels.
/// </summary>
/// <typeparam name="T">The event data type published and subscribed through this event.</typeparam>
public class AsyncEvent<T> : IAsyncEvent<T>
{
    /// <summary>
    /// Stores asynchronous subscription snapshots for the common channel and named channels. Hidden from the debugger.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly SubscriptionStore<SubscriptionAsync<T>> subscriptions = new();

    /// <summary>
    /// Asynchronously publishes <paramref name="event"/> to the common channel.
    /// </summary>
    /// <param name="event">The event data to publish.</param>
    /// <returns>A task that completes when all subscribed callbacks have finished.</returns>
    public TaskEx PublishAsync(T @event)
    {
        return PublishCoreAsync(null, @event);
    }

    /// <summary>
    /// Asynchronously publishes <paramref name="event"/> to <paramref name="channel"/> and awaits all subscriptions
    /// registered for that channel.
    /// </summary>
    /// <param name="channel">The channel that receives the event.</param>
    /// <param name="event">The event data delivered to subscribers.</param>
    /// <returns>A task that completes when all subscribed callbacks have finished.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="channel"/> is <see langword="null"/>.</exception>
    public TaskEx PublishAsync(string channel, T @event)
    {
        _ = channel ?? throw new ArgumentNullException(nameof(channel));
        return PublishCoreAsync(channel, @event);
    }

    private async TaskEx PublishCoreAsync(string? channel, T value)
    {
        SubscriptionAsync<T>[] snapshot = subscriptions.Snapshot(channel);
        for (int i = snapshot.Length - 1; i >= 0; i--)
        {
            await snapshot[i].InvokeAsync(value).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Subscribes an asynchronous callback to the common channel with the specified thread policy.
    /// </summary>
    /// <param name="subscribe">The asynchronous callback invoked when the event is published.</param>
    /// <param name="threadPolicy">Determines the thread context in which <paramref name="subscribe"/> runs.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    public IUnsubscrible Subscribe(Func<T, Task> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current)
    {
        return SubscribeCore(null, subscribe, threadPolicy);
    }

    /// <summary>
    /// Subscribes an asynchronous callback to the specified channel with the given thread policy.
    /// </summary>
    /// <param name="channel">The channel whose publications are observed.</param>
    /// <param name="subscribe">The asynchronous callback invoked when an event is published on <paramref name="channel"/>.</param>
    /// <param name="threadPolicy">Determines the thread context in which <paramref name="subscribe"/> runs.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="channel"/> is <see langword="null"/>.</exception>
    public IUnsubscrible Subscribe(string channel, Func<T, Task> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current)
    {
        _ = channel ?? throw new ArgumentNullException(nameof(channel));
        return SubscribeCore(channel, subscribe, threadPolicy);
    }

    private IUnsubscrible SubscribeCore(string? channel, Func<T, Task> subscribe, EventThreadPolicy threadPolicy)
    {
        _ = subscribe ?? throw new ArgumentNullException(nameof(subscribe));
        EventPolicy.Validate(threadPolicy);
        return subscriptions.Add(channel, new SubscriptionAsync<T>(subscribe, threadPolicy, SynchronizationContext.Current));
    }

    /// <summary>
    /// Represents an asynchronous subscription along with its execution policy and captured synchronization context.
    /// </summary>
    /// <typeparam name="TE">The event data type passed to the subscription callback.</typeparam>
    /// <param name="Subscribe">The asynchronous callback invoked when the event is published.</param>
    /// <param name="ThreadPolicy">The policy controlling how <paramref name="Subscribe"/> is dispatched.</param>
    /// <param name="Context">The synchronization context captured at subscription time, when available.</param>
    private record SubscriptionAsync<TE>(Func<TE, Task> Subscribe, EventThreadPolicy ThreadPolicy, SynchronizationContext? Context)
    {
        /// <summary>
        /// Dispatches the asynchronous subscription callback according to <see cref="ThreadPolicy"/>.
        /// </summary>
        /// <param name="parameter">The event data passed to the callback.</param>
        /// <returns>A task that completes when the dispatched callback finishes.</returns>
        public Task InvokeAsync(TE parameter)
        {
            switch (ThreadPolicy)
            {
                case EventThreadPolicy.Current:
                    if (Context is null)
                    {
                        return Subscribe(parameter);
                    }
                    else
                    {
                        TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

                        (SubscriptionAsync<TE>, TaskCompletionSource<bool>, TE) valueTuple = ValueTuple.Create(this, completion, parameter);

                        Context.Post(
                            static async o =>
                            {
                                (SubscriptionAsync<TE> subscription, TaskCompletionSource<bool> completion, TE parameter) = ((SubscriptionAsync<TE>, TaskCompletionSource<bool>, TE))o!;

                                try
                                {
                                    await subscription.Subscribe(parameter);

                                    completion.TrySetResult(true);
                                }
                                catch (OperationCanceledException)
                                {
                                    completion.TrySetCanceled();
                                }
                                catch (Exception exception)
                                {
                                    completion.TrySetException(exception);
                                }
                            },
                            valueTuple
                        );

                        return completion.Task;
                    }
                case EventThreadPolicy.PublishThread:
                {
                    return Subscribe(parameter);
                }
                case EventThreadPolicy.NewThread:
                {
                    (SubscriptionAsync<TE>, TE) valueTuple = ValueTuple.Create(this, parameter);

                    return Task.Factory.StartNew(
                        static (o) =>
                        {
                            (SubscriptionAsync<TE> subscription, TE parameter) = ((SubscriptionAsync<TE>, TE))o!;

                            subscription.Subscribe(parameter);
                        },
                        valueTuple
                    );
                }
                default:
                {
                    return Task.CompletedTask;
                }
            }
        }
    }
}

/// <summary>
/// Implements a subscription handle that removes a stored event entry from a list when disposed or unsubscribed.
/// </summary>
public class Unsubscrible : IUnsubscrible
{
    /// <summary>
    /// Holds the action that removes the subscription. It is exchanged with <see langword="null"/> on first disposal.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private Action? unsubscribe;

    /// <summary>
    /// Creates a handle that removes <paramref name="event"/> from <paramref name="eventMaps"/> when disposed.
    /// </summary>
    /// <param name="eventMaps">The collection containing event entries; access is synchronized through its lock.</param>
    /// <param name="event">The event entry to remove from <paramref name="eventMaps"/>.</param>
    public Unsubscrible(List<object> eventMaps, object @event)
    {
        _ = eventMaps ?? throw new ArgumentNullException(nameof(eventMaps));
        _ = @event ?? throw new ArgumentNullException(nameof(@event));
        unsubscribe = () =>
        {
            lock (eventMaps)
            {
                for (int i = 0; i < eventMaps.Count; i++)
                {
                    if (ReferenceEquals(eventMaps[i], @event))
                    {
                        eventMaps.RemoveAt(i);
                        break;
                    }
                }
            }
        };
    }

    internal Unsubscrible(Action unsubscribe)
    {
        this.unsubscribe = unsubscribe;
    }

    /// <summary>
    /// Removes the subscription once and releases the callback reference.
    /// </summary>
    void IDisposable.Dispose()
    {
        Interlocked.Exchange(ref unsubscribe, null)?.Invoke();
    }

    /// <summary>
    /// Removes the subscription by delegating to <see cref="IDisposable.Dispose"/>.
    /// </summary>
    void IUnsubscrible.Unsubscribe()
    {
        ((IDisposable)this).Dispose();
    }
}
