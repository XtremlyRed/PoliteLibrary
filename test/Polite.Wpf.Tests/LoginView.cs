using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Polite.Wpf.Tests;

public sealed class LoginView : UserControl
{
    public LoginView()
        : this(new LoginViewModel()) { }

    public LoginView(LoginViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        FluentWpf
            .Build(this, viewModel)
            .Width(360)
            .Height(320)
            .Margin(5)
            .Content(form =>
                form.Build<StackPanel>()
                    .Orientation(Orientation.Vertical)
                    .Margin(new Thickness(24))
                    .Child(title =>
                        title
                            .Build<TextBlock>() //
                            .Text("Sign in")
                            .FontSize(20)
                            .FontWeight(FontWeights.SemiBold)
                            .Margin(0, 0, 0, 16)
                    )
                    .Child(username =>
                        username
                            .Build<TextBox>() //
                            .Height(32)
                            .Margin(new Thickness(0, 0, 0, 8))
                            .Text(vm => vm.Username, binding => binding.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged)
                    )
                    .Child(password =>
                        password
                            .Build<PasswordBox>()
                            .Height(32)
                            .Margin(0, 0, 0, 8)
                            // PasswordBox.Password is not a dependency property, so synchronize it through PasswordChanged.
                            .OnPasswordChanged(
                                (sender, args) =>
                                {
                                    if (sender is PasswordBox passwordBox)
                                    {
                                        viewModel.Password = passwordBox.Password;
                                    }
                                }
                            )
                    )
                    .Child(loginButton =>
                        loginButton
                            .Build<Button>() //
                            .Content("Login")
                            .Height(36)
                            .Margin(new Thickness(0, 8, 0, 8))
                            .IsDefault(true)
                            .IsEnabled(vm => vm.CanLogin)
                            .Command(vm => vm.LoginCommand)
                            .CommandParameter(vm => vm)
                    )
                    .Child(status =>
                        status
                            .Build<TextBlock>() //
                            .Text(vm => vm.StatusMessage)
                            .TextWrapping(TextWrapping.Wrap)
                    )
            );
    }
}
