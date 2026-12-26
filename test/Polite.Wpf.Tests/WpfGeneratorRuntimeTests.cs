using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class WpfGeneratorRuntimeTests
{
    [TestMethod]
    public void DependencyPropertiesApplyMetadataCoercionAndReadOnlyKey()
    {
        RunOnSta(() =>
        {
            var control = new GeneratedControl();
            Assert.AreEqual(5, control.Count);
            var metadata = (FrameworkPropertyMetadata)GeneratedControl.CountProperty.GetMetadata(typeof(GeneratedControl));
            Assert.IsTrue(metadata.BindsTwoWayByDefault);
            Assert.AreEqual(UpdateSourceTrigger.PropertyChanged, metadata.DefaultUpdateSourceTrigger);
            control.Count = 20;
            Assert.AreEqual(10, control.Count);
            Assert.AreEqual(1, control.ChangeCount);
            Assert.AreEqual(5, control.LastOldValue);
            Assert.AreEqual(10, control.LastNewValue);
            Assert.AreEqual(0, control.State);
            control.SetState(7);
            Assert.AreEqual(7, control.State);
            Assert.IsTrue(GeneratedControl.StateProperty.ReadOnly);
            Assert.ThrowsExactly<InvalidOperationException>(() => control.SetValue(GeneratedControl.StateProperty, 9));
        });
    }

    [TestMethod]
    public void RoutedEventAddsRaisesAndRemovesHandler()
    {
        RunOnSta(() =>
        {
            var control = new GeneratedControl();
            var calls = 0;
            object? sender = null;
            RoutedEventHandler handler = (source, _) => { calls++; sender = source; };
            Assert.AreEqual(RoutingStrategy.Bubble, GeneratedControl.ActivatedEvent.RoutingStrategy);
            Assert.AreEqual(typeof(GeneratedControl), GeneratedControl.ActivatedEvent.OwnerType);
            control.Activated += handler;
            control.RaiseEvent(new RoutedEventArgs(GeneratedControl.ActivatedEvent));
            Assert.AreEqual(1, calls);
            Assert.AreSame(control, sender);
            control.Activated -= handler;
            control.RaiseEvent(new RoutedEventArgs(GeneratedControl.ActivatedEvent));
            Assert.AreEqual(1, calls);
        });
    }

    [TestMethod]
    public void ResourceTypeMarkupExtensionBindsToWrapperInstance()
    {
        RunOnSta(() =>
        {
            var extension = new GeneratedStringsViewExtension(GeneratedStringsViewKeys.Greeting);
            Assert.AreEqual(GeneratedStringsViewKeys.Greeting, extension.Key);
            Assert.AreEqual("Hello", GeneratedStringsView.GetString(GeneratedStringsViewKeys.Greeting));
            object value = extension.ProvideValue(new EmptyServiceProvider());
            Binding binding = (Binding)value;
            Assert.AreEqual("Greeting", binding.Path.Path);
            Assert.AreSame(GeneratedStringsView.Instance, binding.Source);
            var defaultExtension = new GeneratedStringsViewExtension();
            Assert.AreEqual(default(GeneratedStringsViewKeys), defaultExtension.Key);
            Assert.AreEqual(".", defaultExtension.ProvideValue(new EmptyServiceProvider()) is Binding initialBinding ? initialBinding.Path.Path : null);
            defaultExtension.Key = GeneratedStringsViewKeys.Greeting;
            Assert.AreEqual(GeneratedStringsViewKeys.Greeting, defaultExtension.Key);
            Binding updatedBinding = (Binding)defaultExtension.ProvideValue(new EmptyServiceProvider());
            Assert.AreEqual("Greeting", updatedBinding.Path.Path);
            Assert.AreSame(GeneratedStringsView.Instance, updatedBinding.Source);
        });
    }

    private static void RunOnSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { error = exception; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}

public partial class GeneratedControl : UIElement
{
    [DependencyProperty(5, nameof(OnCountChanged), nameof(CoerceCount), MetadataOptions = FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged)]
    public partial int Count { get; set; }

    [DependencyProperty(IsReadOnly = true)]
    public partial int State { get; private set; }

    [RoutedEvent]
    public partial event RoutedEventHandler? Activated;

    public int ChangeCount { get; private set; }
    public int LastOldValue { get; private set; }
    public int LastNewValue { get; private set; }
    public void SetState(int value) => State = value;

    private static void OnCountChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (GeneratedControl)sender;
        control.ChangeCount++;
        control.LastOldValue = (int)args.OldValue;
        control.LastNewValue = (int)args.NewValue;
    }

    private static object CoerceCount(DependencyObject sender, object value) => Math.Min((int)value, 10);
}

public static class GeneratedStrings
{
    public static string Greeting => "Hello";
}

[ResourceTypeWrapper(typeof(GeneratedStrings))]
[ResourceTypeMarkup]
public partial class GeneratedStringsView
{


    void sss()
    {
        GeneratedStringsViewExtension a = null;
    }

}

internal sealed class EmptyServiceProvider : IServiceProvider
{
    public object? GetService(Type serviceType) => null;
}
