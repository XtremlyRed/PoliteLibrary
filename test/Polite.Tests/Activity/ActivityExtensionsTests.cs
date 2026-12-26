namespace Polite.Tests.Activities;

/// <summary>
/// Verifies the <see cref="ActivityExtensions"/> helpers, including argument validation, activity creation,
/// null-element filtering, reference deduplication, and insertion-order execution.
/// </summary>
[TestClass]
public sealed class ActivityExtensionsTests
{
    [TestMethod]
    public void AddAsyncDelegateThrowsWhenCompositeIsNull()
    {
        CompositeActivity composite = null!;
        Func<IContext, Task> funcTask = _ => Task.CompletedTask;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add("async", funcTask));

        Assert.AreEqual("compositeActivity", exception.ParamName);
    }

    [TestMethod]
    public void AddAsyncDelegateThrowsWhenNameIsNull()
    {
        var composite = new CompositeActivity("root");
        string name = null!;
        Func<IContext, Task> funcTask = _ => Task.CompletedTask;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add(name, funcTask));

        Assert.AreEqual("name", exception.ParamName);
        Assert.AreEqual(0, ActivityTestReflection.GetActivities(composite).Count);
    }

    [TestMethod]
    public void AddAsyncDelegateThrowsWhenFuncTaskIsNull()
    {
        var composite = new CompositeActivity("root");
        Func<IContext, Task> funcTask = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add("async", funcTask));

        Assert.AreEqual("funcTask", exception.ParamName);
        Assert.AreEqual(0, ActivityTestReflection.GetActivities(composite).Count);
    }

    [TestMethod]
    public async Task AddAsyncDelegateAddsNamedFuncTaskActivity()
    {
        var composite = new CompositeActivity("root");
        var context = new Context();
        IContext? receivedContext = null;
        int invocations = 0;
        Func<IContext, Task> funcTask = currentContext =>
        {
            invocations++;
            receivedContext = currentContext;
            return Task.CompletedTask;
        };

        composite.Add("async", funcTask);

        HashSet<Activity> activities = ActivityTestReflection.GetActivities(composite);
        Assert.AreEqual(1, activities.Count);
        Activity activity = activities.Single();
        Assert.IsInstanceOfType<FuncTaskActivity>(activity);
        Assert.AreEqual("async", activity.Name);
        Assert.AreEqual(0, invocations);

        await composite.RunAsync(context);

        Assert.AreEqual(1, invocations);
        Assert.AreSame(context, receivedContext);
    }

    [TestMethod]
    public void AddSyncDelegateThrowsWhenCompositeIsNull()
    {
        CompositeActivity composite = null!;
        Action<IContext> action = _ => { };

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add("sync", action));

        Assert.AreEqual("compositeActivity", exception.ParamName);
    }

    [TestMethod]
    public void AddSyncDelegateThrowsWhenNameIsNull()
    {
        var composite = new CompositeActivity("root");
        string name = null!;
        Action<IContext> action = _ => { };

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add(name, action));

        Assert.AreEqual("name", exception.ParamName);
        Assert.AreEqual(0, ActivityTestReflection.GetActivities(composite).Count);
    }

    [TestMethod]
    public void AddSyncDelegateThrowsWhenActionIsNull()
    {
        var composite = new CompositeActivity("root");
        Action<IContext> action = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add("sync", action));

        Assert.AreEqual("action", exception.ParamName);
        Assert.AreEqual(0, ActivityTestReflection.GetActivities(composite).Count);
    }

    [TestMethod]
    public async Task AddSyncDelegateAddsNamedActionActivity()
    {
        var composite = new CompositeActivity("root");
        var context = new Context();
        IContext? receivedContext = null;
        int invocations = 0;
        Action<IContext> action = currentContext =>
        {
            invocations++;
            receivedContext = currentContext;
        };

        composite.Add("sync", action);

        HashSet<Activity> activities = ActivityTestReflection.GetActivities(composite);
        Assert.AreEqual(1, activities.Count);
        Activity activity = activities.Single();
        Assert.IsInstanceOfType<ActionActivity>(activity);
        Assert.AreEqual("sync", activity.Name);
        Assert.AreEqual(0, invocations);

        await composite.RunAsync(context);

        Assert.AreEqual(1, invocations);
        Assert.AreSame(context, receivedContext);
    }

    [TestMethod]
    public void AddActivitiesThrowsWhenCompositeIsNull()
    {
        CompositeActivity composite = null!;
        IEnumerable<Activity> activities = new Activity[] { new ActionActivity("child", _ => { }) };

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add(activities));

        Assert.AreEqual("compositeActivity", exception.ParamName);
    }

    [TestMethod]
    public void AddActivitiesThrowsWhenActivitiesIsNull()
    {
        var composite = new CompositeActivity("root");
        IEnumerable<Activity> activities = null!;

        ArgumentNullException exception = Assert.ThrowsExactly<ArgumentNullException>(
            () => composite.Add(activities));

        Assert.AreEqual("activities", exception.ParamName);
        Assert.AreEqual(0, ActivityTestReflection.GetActivities(composite).Count);
    }

    [TestMethod]
    public async Task AddActivitiesSkipsNullElementsAndDuplicateReferences()
    {
        int firstInvocations = 0;
        int secondInvocations = 0;
        var first = new ActionActivity("first", _ => firstInvocations++);
        var second = new ActionActivity("second", _ => secondInvocations++);
        var composite = new CompositeActivity("root");

        composite.Add(new Activity[] { first, null!, second, first });

        HashSet<Activity> activities = ActivityTestReflection.GetActivities(composite);
        Assert.AreEqual(2, activities.Count);
        Assert.IsTrue(activities.Contains(first));
        Assert.IsTrue(activities.Contains(second));

        await composite.RunAsync(new Context());

        Assert.AreEqual(1, firstInvocations);
        Assert.AreEqual(1, secondInvocations);
    }

    [TestMethod]
    public async Task AddActivitiesAcceptsIndividualActivities()
    {
        int firstInvocations = 0;
        int secondInvocations = 0;
        var first = new ActionActivity("first", _ => firstInvocations++);
        var second = new ActionActivity("second", _ => secondInvocations++);
        var composite = new CompositeActivity("root");

        composite.Add(first, second);

        Assert.AreEqual(2, ActivityTestReflection.GetActivities(composite).Count);

        await composite.RunAsync(new Context());

        Assert.AreEqual(1, firstInvocations);
        Assert.AreEqual(1, secondInvocations);
    }

    [TestMethod]
    public async Task AddActivitiesAcceptsEmptyCollection()
    {
        var composite = new CompositeActivity("root");

        composite.Add(Array.Empty<Activity>());

        Assert.AreEqual(0, ActivityTestReflection.GetActivities(composite).Count);
        ValueTask runTask = composite.RunAsync(new Context());
        Assert.IsTrue(runTask.IsCompletedSuccessfully);
        await runTask;
    }

    [TestMethod]
    public async Task AddActivitiesAddsDistinctInstancesWithSameName()
    {
        int firstInvocations = 0;
        int secondInvocations = 0;
        var first = new ActionActivity("same", _ => firstInvocations++);
        var second = new ActionActivity("same", _ => secondInvocations++);
        var composite = new CompositeActivity("root");

        composite.Add(first, second);

        Assert.AreEqual(2, ActivityTestReflection.GetActivities(composite).Count);

        await composite.RunAsync(new Context());

        Assert.AreEqual(1, firstInvocations);
        Assert.AreEqual(1, secondInvocations);
    }

    [TestMethod]
    public async Task AddMixedDelegatesExecutesInInsertionOrderWithSameContext()
    {
        var composite = new CompositeActivity("root");
        var context = new Context();
        var events = new List<string>();
        var receivedContexts = new List<IContext>();
        Func<IContext, Task> asyncCallback = currentContext =>
        {
            events.Add("async");
            receivedContexts.Add(currentContext);
            return Task.CompletedTask;
        };
        Action<IContext> syncCallback = currentContext =>
        {
            events.Add("sync");
            receivedContexts.Add(currentContext);
        };

        composite.Add("async", asyncCallback);
        composite.Add("sync", syncCallback);

        await composite.RunAsync(context);

        CollectionAssert.AreEqual(new[] { "async", "sync" }, events);
        Assert.AreEqual(2, receivedContexts.Count);
        Assert.AreSame(context, receivedContexts[0]);
        Assert.AreSame(context, receivedContexts[1]);
    }
}
