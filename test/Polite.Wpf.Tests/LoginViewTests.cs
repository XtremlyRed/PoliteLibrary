using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

[TestClass]
public sealed class LoginViewTests
{
    [TestMethod]
    public void LoginViewBindsCredentialsAndLoginCommand()
    {
        StaTestHelper.Run(() =>
        {
            LoginViewModel viewModel = new();
            LoginView view = new(viewModel);

            StackPanel form = Assert.IsInstanceOfType<StackPanel>(view.Content);
            Assert.AreEqual(5, form.Children.Count);
            TextBlock title = Assert.IsInstanceOfType<TextBlock>(form.Children[0]);
            TextBox username = Assert.IsInstanceOfType<TextBox>(form.Children[1]);
            PasswordBox password = Assert.IsInstanceOfType<PasswordBox>(form.Children[2]);
            Button loginButton = Assert.IsInstanceOfType<Button>(form.Children[3]);
            TextBlock status = Assert.IsInstanceOfType<TextBlock>(form.Children[4]);

            Assert.AreEqual("Sign in", title.Text);
            Assert.AreSame(viewModel, view.DataContext);
            Assert.AreSame(viewModel, username.DataContext);
            Assert.AreSame(viewModel, password.DataContext);
            Assert.AreSame(viewModel, loginButton.DataContext);
            Assert.AreSame(viewModel, status.DataContext);
            Assert.IsTrue(loginButton.IsDefault);

            WithHostedView(view, _ =>
            {
                Assert.AreEqual("Username", AssertBinding(username, TextBox.TextProperty).ParentBinding.Path.Path);
                Assert.AreEqual("LoginCommand", AssertBinding(loginButton, Button.CommandProperty).ParentBinding.Path.Path);
                Assert.AreEqual("CanLogin", AssertBinding(loginButton, UIElement.IsEnabledProperty).ParentBinding.Path.Path);
                Assert.AreEqual("StatusMessage", AssertBinding(status, TextBlock.TextProperty).ParentBinding.Path.Path);

                Assert.IsFalse(loginButton.IsEnabled);

                username.Text = "admin";
                password.Password = "password";

                Assert.AreEqual("admin", viewModel.Username);
                Assert.AreEqual("password", viewModel.Password);
                Assert.IsTrue(viewModel.CanLogin);
                Assert.IsTrue(loginButton.IsEnabled);

                Assert.IsNotNull(loginButton.Command);
                loginButton.Command.Execute(null);

                Assert.IsTrue(viewModel.IsAuthenticated);
                Assert.AreEqual("Welcome, admin.", viewModel.StatusMessage);
                Assert.AreEqual("Welcome, admin.", status.Text);
            });
        });
    }

    [TestMethod]
    public void LoginViewShowsFailureMessageForInvalidCredentials()
    {
        StaTestHelper.Run(() =>
        {
            LoginViewModel viewModel = new();
            LoginView view = new(viewModel);
            StackPanel form = Assert.IsInstanceOfType<StackPanel>(view.Content);
            TextBox username = Assert.IsInstanceOfType<TextBox>(form.Children[1]);
            PasswordBox password = Assert.IsInstanceOfType<PasswordBox>(form.Children[2]);
            Button loginButton = Assert.IsInstanceOfType<Button>(form.Children[3]);
            TextBlock status = Assert.IsInstanceOfType<TextBlock>(form.Children[4]);

            WithHostedView(view, _ =>
            {
                username.Text = "admin";
                password.Password = "wrong-password";
                Assert.IsNotNull(loginButton.Command);
                loginButton.Command.Execute(null);

                Assert.IsFalse(viewModel.IsAuthenticated);
                Assert.AreEqual("Invalid username or password.", viewModel.StatusMessage);
                Assert.AreEqual("Invalid username or password.", status.Text);
            });
        });
    }

    private static void WithHostedView(LoginView view, Action<Window> test)
    {
        Window window = new()
        {
            Content = view,
            ShowActivated = false,
            ShowInTaskbar = false,
            Visibility = Visibility.Hidden,
        };

        window.Show();

        try
        {
            test(window);
        }
        finally
        {
            window.Close();
        }
    }

    private static BindingExpression AssertBinding(DependencyObject target, DependencyProperty property)
    {
        BindingExpression? expression = BindingOperations.GetBindingExpression(target, property);
        Assert.IsNotNull(expression);
        return expression;
    }
}
