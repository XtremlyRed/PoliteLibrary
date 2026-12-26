using System.Diagnostics;

namespace Polite;

/// <summary>
/// Defines a synchronous command that can be stored in and executed by <see cref="CommandQueue{T}"/>.
/// </summary>
/// <remarks>
/// Implementations supply both their scheduling policy through <see cref="CommandType"/> and the work to perform when
/// selected by the queue.
/// </remarks>
public interface ICommandItem
{
    /// <summary>
    /// Gets the scheduling policy that controls whether the command runs once or continuously.
    /// </summary>
    /// <value>The queue behavior applied to this command.</value>
    CommandType CommandType { get; }

    /// <summary>
    /// Runs the command's synchronous work.
    /// </summary>
    /// <remarks>
    /// The queue invokes this method after selecting the command; any exception thrown by the command propagates to
    /// the caller of the queue.
    /// </remarks>
    void Execute();
}

/// <summary>
/// Defines an asynchronous command that can be stored in and executed by <see cref="AsyncCommandQueue{T}"/>.
/// </summary>
/// <remarks>
/// Implementations supply both their scheduling policy through <see cref="CommandType"/> and the asynchronous work to
/// perform when selected by the queue.
/// </remarks>
public interface IAsyncCommandItem
{
    /// <summary>
    /// Gets the scheduling policy that controls whether the command runs once or continuously.
    /// </summary>
    /// <value>The queue behavior applied to this command.</value>
    CommandType CommandType { get; }

    /// <summary>
    /// Runs the command's asynchronous work.
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation and completes when the command finishes.
    /// </returns>
    Task ExecuteAsync();
}

/// <summary>
/// Describes how a queued command is retained and scheduled by the command queue.
/// </summary>
public enum CommandType
{
    /// <summary>
    /// The command is executed once and removed from the queue when selected.
    /// </summary>
    Once,

    /// <summary>
    /// The command stays in the queue and is executed repeatedly in round-robin order.
    /// </summary>
    Continuous,
}

/// <summary>
/// Provides a thread-safe queue for synchronous <see cref="ICommandItem"/> implementations.
/// </summary>
/// <typeparam name="T">The concrete command type stored in the queue.</typeparam>
/// <remarks>
/// This wrapper delegates all storage, locking, and scheduling to <see cref="CommandPacket{T}"/>. Override the virtual
/// members to customize queue behavior while preserving the default thread-safe implementation.
/// </remarks>
public class CommandQueue<T>
    where T : ICommandItem
{
    /// <summary>
    /// Holds the internal packet that stores commands and coordinates thread-safe scheduling.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly CommandPacket<T> commandPacket = new();

    /// <summary>
    /// Gets the number of commands currently tracked by the queue.
    /// </summary>
    /// <value>
    /// The number of accepted commands. One-time commands are removed from this count when dequeued, while continuous
    /// commands remain counted for as long as they stay in the queue.
    /// </value>
    public int Count => commandPacket.commandCounter;

    /// <summary>
    /// Adds a synchronous command to the queue according to its <see cref="ICommandItem.CommandType"/>.
    /// </summary>
    /// <param name="command">The command to add; a <see langword="null"/> value is ignored.</param>
    public virtual void Append(T command)
    {
        commandPacket.Append(command);
    }

    /// <summary>
    /// Adds a sequence of synchronous commands to the queue.
    /// </summary>
    /// <param name="commands">The commands to add; a <see langword="null"/> sequence is ignored.</param>
    /// <remarks>
    /// Each entry is routed individually, so <see langword="null"/> or unsupported entries inside the sequence are
    /// skipped without aborting the remaining entries.
    /// </remarks>
    public virtual void AppendRange(IEnumerable<T> commands)
    {
        commandPacket.AppendRange(commands);
    }

    /// <summary>
    /// Executes the next available synchronous command using the queue's scheduling policy.
    /// </summary>
    /// <remarks>
    /// One-time commands are selected first in FIFO order. When no one-time command is pending, continuous commands are
    /// selected in round-robin order. If the queue is empty, this method does nothing.
    /// </remarks>
    public virtual void Execute()
    {
        if (commandPacket.TryGetCommandItem(out T commandItem))
        {
            commandItem.Execute();
        }
    }
}

/// <summary>
/// Provides a thread-safe queue for asynchronous <see cref="IAsyncCommandItem"/> implementations.
/// </summary>
/// <typeparam name="T">The concrete asynchronous command type stored in the queue.</typeparam>
/// <remarks>
/// This wrapper delegates all storage, locking, and scheduling to <see cref="CommandPacket{T}"/>. Override the virtual
/// members to customize queue behavior while preserving the default thread-safe implementation.
/// </remarks>
public class AsyncCommandQueue<T>
    where T : IAsyncCommandItem
{
    /// <summary>
    /// Holds the internal packet that stores commands and coordinates thread-safe scheduling.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly CommandPacket<T> commandPacket = new();

    /// <summary>
    /// Gets the number of commands currently tracked by the queue.
    /// </summary>
    /// <value>
    /// The number of accepted commands. One-time commands are removed from this count when dequeued, while continuous
    /// commands remain counted for as long as they stay in the queue.
    /// </value>
    public int Count => commandPacket.commandCounter;

    /// <summary>
    /// Adds an asynchronous command to the queue according to its <see cref="IAsyncCommandItem.CommandType"/>.
    /// </summary>
    /// <param name="command">The command to add; a <see langword="null"/> value is ignored.</param>
    public virtual void Append(T command)
    {
        commandPacket.Append(command);
    }

    /// <summary>
    /// Adds a sequence of asynchronous commands to the queue.
    /// </summary>
    /// <param name="commands">The commands to add; a <see langword="null"/> sequence is ignored.</param>
    /// <remarks>
    /// Each entry is routed individually, so <see langword="null"/> or unsupported entries inside the sequence are
    /// skipped without aborting the remaining entries.
    /// </remarks>
    public virtual void AppendRange(IEnumerable<T> commands)
    {
        commandPacket.AppendRange(commands);
    }

    /// <summary>
    /// Executes the next available asynchronous command using the queue's scheduling policy.
    /// </summary>
    /// <remarks>
    /// One-time commands are selected first in FIFO order. When no one-time command is pending, continuous commands are
    /// selected in round-robin order. If the queue is empty, the returned task completes without invoking a command.
    /// </remarks>
    /// <returns>
    /// A task that completes after the selected command, if any, has finished executing.
    /// </returns>
    public virtual async Task ExecuteAsync()
    {
        if (commandPacket.TryGetCommandItem(out T commandItem))
        {
            await commandItem.ExecuteAsync().ConfigureAwait(false);
        }
    }
}

/// <summary>
/// Implements the shared storage and scheduling logic used by synchronous and asynchronous command queues.
/// </summary>
/// <typeparam name="T">The command type stored by the packet.</typeparam>
/// <remarks>
/// Thread safety is provided by a lightweight integer spin lock stored in <c>optFlag</c>. Every append and selection
/// operation acquires the lock with <see cref="Interlocked.CompareExchange(ref int, int, int)"/> and releases it in a
/// <see langword="finally"/> block.
/// </remarks>
internal class CommandPacket<T> : List<T>
{
    /// <summary>
    /// Stores the spin-lock state: <c>0</c> means unlocked and <c>1</c> means locked.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int optFlag;

    /// <summary>
    /// Tracks the current round-robin position for continuous commands.
    /// </summary>
    /// <remarks>
    /// The value starts at <c>-1</c> so that the first increment selects index <c>0</c>.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private int executeIndex = -1;

    /// <summary>
    /// Stores one-time commands in first-in, first-out order.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly Queue<T> onceItems = new Queue<T>();

    /// <summary>
    /// Exposes the number of commands currently held by the packet to the outer queue wrappers.
    /// </summary>
    /// <remarks>
    /// The counter is incremented for every accepted command and decremented only when a one-time command is dequeued.
    /// </remarks>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public int commandCounter;

    /// <summary>
    /// Selects the next command to execute according to the queue's scheduling policy.
    /// </summary>
    /// <param name="commandItem">
    /// When this method returns <see langword="true"/>, receives the selected command; otherwise receives
    /// <see langword="default"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a command was selected; <see langword="false"/> when the queue contains no
    /// executable commands.
    /// </returns>
    /// <remarks>
    /// One-time commands are dequeued first in FIFO order. If no one-time command exists, continuous commands are
    /// selected by advancing the round-robin index. The spin lock is always released before returning.
    /// </remarks>
    internal bool TryGetCommandItem(out T commandItem)
    {
        try
        {
            SpinWait spinWait = default;

            // Acquire exclusive access using a lightweight spin lock.
            while (Interlocked.CompareExchange(ref optFlag, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            // Drain one-time commands before considering continuous commands.
            if (onceItems.Count > 0)
            {
                commandItem = onceItems.Dequeue();

                Interlocked.Decrement(ref commandCounter);

                return true;
            }

            // Fall back to the next continuous command in round-robin order.
            if (this.Count > 0)
            {
                executeIndex++;

                if (executeIndex >= this.Count)
                {
                    executeIndex = 0;
                }

                commandItem = this[executeIndex];

                return true;
            }

            commandItem = default!;
            return false;
        }
        finally
        {
            // Always clear the lock, including when selection throws.
            Interlocked.Exchange(ref optFlag, 0);
        }
    }

    /// <summary>
    /// Adds a single command to the appropriate internal collection.
    /// </summary>
    /// <param name="command">The command to add; <see langword="null"/> is ignored.</param>
    public void Append(T command)
    {
        if (command is null)
        {
            return;
        }

        try
        {
            SpinWait spinWait = default;

            // Enter the critical section before mutating the collections.
            while (Interlocked.CompareExchange(ref optFlag, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            AppendCommand(command);
        }
        finally
        {
            // Leave the critical section even if appending fails.
            Interlocked.Exchange(ref optFlag, 0);
        }
    }

    /// <summary>
    /// Adds a sequence of commands while holding the spin lock for the entire batch.
    /// </summary>
    /// <param name="commands">The commands to add; a <see langword="null"/> sequence is ignored.</param>
    /// <remarks>
    /// Each item is processed by <see cref="AppendCommand(T)"/>, which skips <see langword="null"/> or unsupported
    /// entries without stopping the batch.
    /// </remarks>
    public void AppendRange(IEnumerable<T> commands)
    {
        if (commands is null)
        {
            return;
        }

        try
        {
            SpinWait spinWait = default;

            // Hold the lock across the whole batch to keep insertion order consistent.
            while (Interlocked.CompareExchange(ref optFlag, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            foreach (T? command in commands)
            {
                AppendCommand(command!);
            }
        }
        finally
        {
            // Always release the lock after the batch completes or throws.
            Interlocked.Exchange(ref optFlag, 0);
        }
    }

    /// <summary>
    /// Routes a command to the one-time queue or the continuous list based on its runtime contract and
    /// <see cref="CommandType"/>.
    /// </summary>
    /// <param name="command">The command to route; <see langword="null"/> and unsupported commands are ignored.</param>
    /// <remarks>
    /// Both <see cref="ICommandItem"/> and <see cref="IAsyncCommandItem"/> are supported. A command whose
    /// <see cref="CommandType"/> is neither <see cref="CommandType.Once"/> nor <see cref="CommandType.Continuous"/> is
    /// skipped without incrementing the counter.
    /// </remarks>
    private void AppendCommand(T command)
    {
        if (command is ICommandItem commandItem)
        {
            if (commandItem.CommandType == CommandType.Once)
            {
                onceItems.Enqueue(command);
                Interlocked.Increment(ref commandCounter);
            }
            else if (commandItem.CommandType == CommandType.Continuous)
            {
                this.Add(command);
                Interlocked.Increment(ref commandCounter);
            }
        }
        else if (command is IAsyncCommandItem asyncCommandItem)
        {
            if (asyncCommandItem.CommandType == CommandType.Once)
            {
                onceItems.Enqueue(command);
                Interlocked.Increment(ref commandCounter);
            }
            else if (asyncCommandItem.CommandType == CommandType.Continuous)
            {
                this.Add(command);
                Interlocked.Increment(ref commandCounter);
            }
        }
    }
}
