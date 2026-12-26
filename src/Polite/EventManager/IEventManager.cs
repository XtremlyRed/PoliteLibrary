namespace Polite;

/// <summary>
/// Exposes methods for obtaining synchronous and asynchronous events by event data type.
/// </summary>
public interface IEventManager
{
    /// <summary>
    /// Gets the shared synchronous event associated with <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The event data type identifying the event.</typeparam>
    /// <returns>The event instance for <typeparamref name="T"/>.</returns>
    IEvent<T> GetEvent<T>();

    /// <summary>
    /// Gets the shared asynchronous event associated with <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The event data type identifying the event.</typeparam>
    /// <returns>The asynchronous event instance for <typeparamref name="T"/>.</returns>
    IAsyncEvent<T> GetAsyncEvent<T>();
}

/// <summary>
/// Defines synchronous event publishing and subscription for event-driven communication.
/// </summary>
/// <remarks>
/// Each publication iterates over a snapshot of subscribers in reverse subscription order. Unsubscribing does not
/// cancel callbacks that were already captured or queued. Inline exceptions stop dispatch and propagate to the
/// publisher; posted or queued callbacks run after publication and their exceptions are handled by the execution
/// environment.
/// </remarks>
/// <typeparam name="TEvent">The type of event data handled by the event system.</typeparam>
public interface IEvent<TEvent>
{
    /// <summary>
    /// Subscribes <paramref name="subscribe"/> to the common channel.
    /// </summary>
    /// <param name="subscribe">The callback invoked when the event is published.</param>
    /// <param name="threadPolicy">Determines the execution context used to invoke <paramref name="subscribe"/>.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    IUnsubscrible Subscribe(Action<TEvent> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current);

    /// <summary>
    /// Publishes <paramref name="event"/> to subscribers of the common channel.
    /// </summary>
    /// <param name="event">The event data delivered to all subscribed callbacks.</param>
    void Publish(TEvent @event);

    /// <summary>
    /// Subscribes <paramref name="subscribe"/> to the specified channel.
    /// </summary>
    /// <param name="channel">The channel whose publications are observed.</param>
    /// <param name="subscribe">The callback invoked when an event is published on <paramref name="channel"/>.</param>
    /// <param name="threadPolicy">Determines the execution context used to invoke <paramref name="subscribe"/>.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    IUnsubscrible Subscribe(string channel, Action<TEvent> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current);

    /// <summary>
    /// Publishes <paramref name="event"/> to subscribers of the specified channel.
    /// </summary>
    /// <param name="channel">The channel that receives the event.</param>
    /// <param name="event">The event data delivered to subscribers of <paramref name="channel"/>.</param>
    void Publish(string channel, TEvent @event);
}

/// <summary>
/// Defines asynchronous event publishing and subscription.
/// </summary>
/// <remarks>
/// Publishing awaits a snapshot of subscribers sequentially in reverse subscription order, including thread-pool
/// and posted callbacks. The first exception or cancellation stops dispatch and propagates to the caller.
/// Unsubscribing does not cancel callbacks that were already captured or queued.
/// </remarks>
/// <typeparam name="TEvent">The type of event data delivered by the event.</typeparam>
public interface IAsyncEvent<TEvent>
{
    /// <summary>
    /// Subscribes an asynchronous callback to the common channel.
    /// </summary>
    /// <param name="subscribe">The asynchronous callback invoked when the event is published.</param>
    /// <param name="threadPolicy">Determines the execution context used to invoke <paramref name="subscribe"/>.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    IUnsubscrible Subscribe(Func<TEvent, Task> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current);

    /// <summary>
    /// Asynchronously publishes <paramref name="event"/> to subscribers of the common channel.
    /// </summary>
    /// <param name="event">The event data delivered to subscribed callbacks.</param>
    /// <returns>A task that completes when all callbacks have finished.</returns>
    TaskEx PublishAsync(TEvent @event);

    /// <summary>
    /// Subscribes an asynchronous callback to the specified channel.
    /// </summary>
    /// <param name="channel">The channel whose publications are observed.</param>
    /// <param name="subscribe">The asynchronous callback invoked when an event is published on <paramref name="channel"/>.</param>
    /// <param name="threadPolicy">Determines the execution context used to invoke <paramref name="subscribe"/>.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    IUnsubscrible Subscribe(string channel, Func<TEvent, Task> subscribe, EventThreadPolicy threadPolicy = EventThreadPolicy.Current);

    /// <summary>
    /// Asynchronously publishes <paramref name="event"/> to subscribers of the specified channel.
    /// </summary>
    /// <param name="channel">The channel that receives the event.</param>
    /// <param name="event">The event data delivered to subscribers of <paramref name="channel"/>.</param>
    /// <returns>A task that completes when all callbacks have finished.</returns>
    TaskEx PublishAsync(string channel, TEvent @event);
}

/// <summary>
/// Determines how event callbacks are dispatched to their execution context.
/// </summary>
public enum EventThreadPolicy
{
    /// <summary>Posts to the synchronization context captured at subscription time, or invokes inline when none was captured.</summary>
    Current,

    /// <summary>Invokes inline on the publishing thread without switching execution context.</summary>
    PublishThread,

    /// <summary>Queues the callback to the thread pool without guaranteeing that a new thread is created.</summary>
    NewThread,
}

/// <summary>
/// Represents a subscription handle that can be disposed or explicitly unsubscribed to stop receiving notifications.
/// </summary>
public interface IUnsubscrible : IDisposable
{
    /// <summary>
    /// Removes the subscription and stops future notifications. Calling this method more than once has no effect.
    /// </summary>
    void Unsubscribe();
}
