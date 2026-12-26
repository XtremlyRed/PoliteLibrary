using System.Reflection;

namespace Polite.Tests.Activities;

/// <summary>
/// Provides reflection access to the internal child-activity storage of <see cref="CompositeActivity"/>.
/// </summary>
internal static class ActivityTestReflection
{
    private static readonly FieldInfo ActivitiesField =
        typeof(CompositeActivity).GetField("activities", BindingFlags.Instance | BindingFlags.NonPublic)!;

    public static HashSet<Activity> GetActivities(CompositeActivity compositeActivity)
    {
        return (HashSet<Activity>)ActivitiesField.GetValue(compositeActivity)!;
    }
}

internal static class ActivityTestHelpers
{
    public static async Task WaitUntilAsync(Func<bool> condition, TimeSpan? timeout = null)
    {
        DateTime deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(5));

        while (!condition())
        {
            if (DateTime.UtcNow >= deadline)
            {
                throw new TimeoutException("The expected activity state was not reached before the timeout.");
            }

            await Task.Delay(10).ConfigureAwait(false);
        }
    }
}

/// <summary>
/// Provides a configurable custom <see cref="Activity"/> implementation for workflow composition tests.
/// </summary>
internal sealed class TestActivity : Activity
{
    private readonly Func<IContext, ValueTask> runAsync;

    public TestActivity(string name, Func<IContext, ValueTask> runAsync)
    {
        Name = name;
        this.runAsync = runAsync;
    }

    public override string Name { get; }

    public override ValueTask RunAsync(IContext context)
    {
        return runAsync(context);
    }
}
