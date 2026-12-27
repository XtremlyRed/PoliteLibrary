using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Polite.Wpf.Tests;

public sealed class LoginView : UserControl
{
    public LoginView()
        : this(new LoginViewModel()) { }

    public LoginView(LoginViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        StyleBuilder baseTextStyle = FluentWpf.Style<TextBlock>()
            .Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap);

        StyleBuilder titleStyle = FluentWpf.Style<TextBlock>()
            .BasedOn(baseTextStyle)
            .Setter(TextBlock.FontSizeProperty, 20d)
            .Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold)
            .Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 16));

        StyleBuilder loginButtonStyle = FluentWpf.Style<Button>()
            .Setter(FrameworkElement.HeightProperty, 36d)
            .Setter(FrameworkElement.MarginProperty, new Thickness(0, 8, 0, 8))
            .Trigger(Button.IsDefaultProperty, true, trigger => trigger
                .Setter(Control.BackgroundProperty, Brushes.SteelBlue));

        DataTemplateBuilder loginButtonTemplate = FluentWpf.DataTemplate<string>()
            .Root<TextBlock>(text => text
                .SetBinding(TextBlock.TextProperty, new Binding("."))
                .SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold));

        FluentWpf
            .Build(this, viewModel)
            .Width(360)
            .Height(320)
            .Margin(5)
            .Resources(resources => resources
                .Add("BaseTextStyle", baseTextStyle)
                .Add("LoginTitleStyle", titleStyle)
                .Add("LoginButtonStyle", loginButtonStyle)
                .Add("LoginButtonTemplate", loginButtonTemplate)
                .Add("LoginAccentBrush", Brushes.SteelBlue))
            .Content(form =>
                form.Build<StackPanel>()
                    .Orientation(Orientation.Vertical)
                    .Margin(new Thickness(24))
                    .Child(title =>
                        title
                            .Build<TextBlock>() //
                            .Style(titleStyle)
                            .Text("Sign in")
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
                            .Style(loginButtonStyle)
                            .ContentTemplate(loginButtonTemplate)
                            .IsDefault(true)
                            .IsEnabled(vm => vm.CanLogin)
                            .Command(vm => vm.LoginCommand)
                            .CommandParameter(vm => vm)
                    )
                    .Child(status =>
                        status
                            .Build<TextBlock>() //
                            .Style(baseTextStyle)
                            .Text(vm => vm.StatusMessage)
                    )
            );
    }
}
