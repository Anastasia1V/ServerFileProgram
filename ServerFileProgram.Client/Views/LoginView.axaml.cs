using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ServerFileProgram.Client.Api;
using ServerFileProgram.Client.ViewModels;
using ServerFileProgram.Shared.Authentication;

namespace ServerFileProgram.Client.Views;

public sealed partial class LoginView : UserControl
{
    private readonly LoginViewModel _viewModel;
    private readonly TextBox _loginInput;
    private readonly TextBox _passwordInput;

    public event Action<LoginResponse>? LoginSucceeded;
    public event EventHandler? RegisterRequested;

    public LoginView(ApiClient apiClient)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        InitializeComponent();
        _viewModel = new LoginViewModel(apiClient);
        _loginInput = this.FindControl<TextBox>("LoginInput")
            ?? throw new InvalidOperationException();
        _passwordInput = this.FindControl<TextBox>("PasswordInput")
            ?? throw new InvalidOperationException();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async void LoginClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            _viewModel.Login = _loginInput.Text ?? string.Empty;
            _viewModel.Password = _passwordInput.Text ?? string.Empty;
            LoginResponse response = await _viewModel.LoginAsync();
            LoginSucceeded?.Invoke(response);
        }
        catch (Exception exception)
        {
            await MessageBoxWindow.ShowAsync(
                GetOwner(),
                "Вход не выполнен",
                exception.Message);
        }
    }

    private void RegisterClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        RegisterRequested?.Invoke(this, EventArgs.Empty);
    }

    private Window? GetOwner()
    {
        return TopLevel.GetTopLevel(this) as Window;
    }
}
