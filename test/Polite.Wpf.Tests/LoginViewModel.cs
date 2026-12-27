using System.ComponentModel;
using System.Windows.Input;

namespace Polite.Wpf.Tests;

public sealed class LoginViewModel : INotifyPropertyChanged
{
    private string username = string.Empty;
    private string password = string.Empty;
    private string statusMessage = "Enter your username and password.";
    private bool isAuthenticated;

    public LoginViewModel()
    {
        LoginCommand = new RelayCommand(Login);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Username
    {
        get => username;
        set
        {
            if (string.Equals(username, value, StringComparison.Ordinal))
            {
                return;
            }

            username = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanLogin));
        }
    }

    public string Password
    {
        get => password;
        set
        {
            if (string.Equals(password, value, StringComparison.Ordinal))
            {
                return;
            }

            password = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanLogin));
        }
    }

    public string StatusMessage
    {
        get => statusMessage;
        private set
        {
            if (string.Equals(statusMessage, value, StringComparison.Ordinal))
            {
                return;
            }

            statusMessage = value;
            OnPropertyChanged();
        }
    }

    public bool IsAuthenticated
    {
        get => isAuthenticated;
        private set
        {
            if (isAuthenticated == value)
            {
                return;
            }

            isAuthenticated = value;
            OnPropertyChanged();
        }
    }

    public bool CanLogin => !string.IsNullOrWhiteSpace(Username) && Password.Length > 0;

    public ICommand LoginCommand { get; }

    private void Login()
    {
        if (!CanLogin)
        {
            return;
        }

        if (string.Equals(Username, "admin", StringComparison.Ordinal) && string.Equals(Password, "password", StringComparison.Ordinal))
        {
            IsAuthenticated = true;
            StatusMessage = $"Welcome, {Username}.";
        }
        else
        {
            IsAuthenticated = false;
            StatusMessage = "Invalid username or password.";
        }
    }

    private void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
