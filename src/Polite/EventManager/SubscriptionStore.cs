namespace Polite;

/// <summary>
/// Maintains thread-safe subscription lists for the common channel and for named channels, publishing immutable
/// snapshots that publishers can iterate without locking.
/// </summary>
/// <typeparam name="TSubscription">The reference type representing a single subscription.</typeparam>
/// <remarks>
/// Mutations are serialized through a private lock, while readers obtain arrays and dictionaries through volatile
/// reads. Published dictionaries and subscription arrays are never mutated after publication.
/// </remarks>
internal sealed class SubscriptionStore<TSubscription>
    where TSubscription : class
{
    /// <summary>
    /// Serializes changes to the channel dictionary and subscription arrays.
    /// </summary>
    private readonly object gate = new();

    /// <summary>
    /// Stores subscriptions registered without a channel name.
    /// </summary>
    private readonly Channel common = new();

    /// <summary>
    /// Maps channel names to their subscription lists. Each update publishes a new dictionary instance.
    /// </summary>
    private Dictionary<string, Channel> channels = new(StringComparer.Ordinal);

    /// <summary>
    /// Adds <paramref name="subscription"/> to <paramref name="channel"/>, or to the common channel when
    /// <paramref name="channel"/> is <see langword="null"/>.
    /// </summary>
    /// <param name="channel">The target channel name, or <see langword="null"/> for the common channel.</param>
    /// <param name="subscription">The subscription to register.</param>
    /// <returns>A handle that removes the subscription when disposed or unsubscribed.</returns>
    public IUnsubscrible Add(string? channel, TSubscription subscription)
    {
        lock (gate)
        {
            if (channel is null)
            {
                Add(common, subscription);
            }
            else if (channels.TryGetValue(channel, out Channel? existing))
            {
                Add(existing, subscription);
            }
            else
            {
                Channel entry = new();
                Add(entry, subscription);
                Dictionary<string, Channel> updated = new(channels, StringComparer.Ordinal) { [channel] = entry };
                Volatile.Write(ref channels, updated);
            }
        }

        return new Unsubscrible(() => Remove(channel, subscription));
    }

    /// <summary>
    /// Gets an immutable snapshot of the subscriptions currently registered for <paramref name="channel"/>.
    /// </summary>
    /// <param name="channel">The channel name, or <see langword="null"/> for the common channel.</param>
    /// <returns>The subscription array for the channel, or an empty array when no subscriptions exist.</returns>
    public TSubscription[] Snapshot(string? channel)
    {
        if (channel is null)
        {
            return Volatile.Read(ref common.Subscriptions);
        }

        Dictionary<string, Channel> snapshot = Volatile.Read(ref channels);
        return snapshot.TryGetValue(channel, out Channel? entry) ? Volatile.Read(ref entry.Subscriptions) : Array.Empty<TSubscription>();
    }

    /// <summary>
    /// Appends <paramref name="subscription"/> to <paramref name="channel"/> by publishing a new array.
    /// </summary>
    /// <param name="channel">The channel whose subscription array is extended.</param>
    /// <param name="subscription">The subscription to append.</param>
    private static void Add(Channel channel, TSubscription subscription)
    {
        TSubscription[] current = channel.Subscriptions;
        TSubscription[] updated = new TSubscription[current.Length + 1];
        Array.Copy(current, updated, current.Length);
        updated[current.Length] = subscription;
        Volatile.Write(ref channel.Subscriptions, updated);
    }

    /// <summary>
    /// Removes the first occurrence of <paramref name="subscription"/> from <paramref name="channel"/> and
    /// discards an empty named channel entry.
    /// </summary>
    /// <param name="channel">The channel name, or <see langword="null"/> for the common channel.</param>
    /// <param name="subscription">The subscription instance to remove.</param>
    private void Remove(string? channel, TSubscription subscription)
    {
        lock (gate)
        {
            Channel entry;
            if (channel is null)
            {
                entry = common;
            }
            else if (!channels.TryGetValue(channel, out entry!))
            {
                return;
            }

            TSubscription[] current = entry.Subscriptions;
            for (var i = 0; i < current.Length; i++)
            {
                if (!ReferenceEquals(current[i], subscription))
                {
                    continue;
                }

                TSubscription[] updated = new TSubscription[current.Length - 1];
                Array.Copy(current, 0, updated, 0, i);
                Array.Copy(current, i + 1, updated, i, current.Length - i - 1);
                Volatile.Write(ref entry.Subscriptions, updated);
                if (channel is not null && updated.Length == 0)
                {
                    Dictionary<string, Channel> updatedChannels = new(channels, StringComparer.Ordinal);
                    updatedChannels.Remove(channel);
                    Volatile.Write(ref channels, updatedChannels);
                }
                return;
            }
        }
    }

    /// <summary>
    /// Holds the current immutable subscription array for one channel.
    /// </summary>
    private sealed class Channel
    {
        /// <summary>
        /// The latest published subscription array. Replaced atomically whenever subscriptions change.
        /// </summary>
        public TSubscription[] Subscriptions = Array.Empty<TSubscription>();
    }
}

/// <summary>
/// Validates event thread policies before subscriptions are created.
/// </summary>
internal static class EventPolicy
{
    /// <summary>
    /// Ensures that <paramref name="policy"/> is a defined <see cref="EventThreadPolicy"/> value.
    /// </summary>
    /// <param name="policy">The thread policy to validate.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="policy"/> is not a supported value.</exception>
    public static void Validate(EventThreadPolicy policy)
    {
        if (policy is not EventThreadPolicy.Current and not EventThreadPolicy.PublishThread and not EventThreadPolicy.NewThread)
        {
            throw new ArgumentOutOfRangeException(nameof(policy), policy, "Unknown event thread policy.");
        }
    }
}
