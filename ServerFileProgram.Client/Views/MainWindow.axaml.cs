using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ServerFileProgram.Client.Api;
using ServerFileProgram.Shared.Authentication;

using ServerFileProgram.Client.Keys;
namespace ServerFileProgram.Client.Views;

public sealed partial class MainWindow : Window
{
    private readonly ApiClient _apiClient;
    private readonly KeysStorage _keyStorage;
    private readonly ContentControl _pageHost;

    public MainWindow()
    {
        InitializeComponent();
        _pageHost = this.FindControl<ContentControl>("PageHost")
            ?? throw new InvalidOperationException(
                "Не найден контейнер страниц MainWindow.");
        _apiClient = new ApiClient();
        _keyStorage = new KeysStorage();
        ShowLoginPage();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void ShowLoginPage()
    {
        LoginView view = new(_apiClient);
        view.LoginSucceeded += LoginSucceeded;
        view.RegisterRequested += RegisterRequested;
        _pageHost.Content = view;
    }

    private void RegisterRequested(object? sender, EventArgs eventArgs)
    {
        RegisterView view = new(_apiClient, _keyStorage);
        view.RegistrationCompleted += RegistrationCompleted;
        view.BackRequested += BackToLoginRequested;
        _pageHost.Content = view;
    }

    private void BackToLoginRequested(object? sender, EventArgs eventArgs)
    {
        ShowLoginPage();
    }

    private void RegistrationCompleted(
        object? sender,
        EventArgs eventArgs)
    {
        ShowLoginPage();
    }

    private void LoginSucceeded(LoginResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        FilesView view = new(
            _apiClient,
            _keyStorage,
            response.UserKeysPath,
            response);
        view.LogoutRequested += LogoutRequested;
        _pageHost.Content = view;
    }

    private void LogoutRequested(object? sender, EventArgs eventArgs)
    {
        _apiClient.Logout();
        ShowLoginPage();
    }

    protected override void OnClosed(EventArgs eventArgs)
    {
        _apiClient.Dispose();
        base.OnClosed(eventArgs);
    }
}
