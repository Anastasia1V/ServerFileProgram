using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using ServerFileProgram.Client.Api;
using ServerFileProgram.Client.ViewModels;

using ServerFileProgram.Client.Keys;
namespace ServerFileProgram.Client.Views;

public sealed partial class RegisterView : UserControl
{
    private readonly RegisterViewModel _viewModel;
    private readonly TextBox _loginInput;
    private readonly TextBox _passwordInput;
    private readonly TextBox _keyFolderInput;

    public event EventHandler? RegistrationCompleted;
    public event EventHandler? BackRequested;

    public RegisterView(
        ApiClient apiClient,
        KeysStorage keyStorage)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        ArgumentNullException.ThrowIfNull(keyStorage);
        InitializeComponent();
        _viewModel = new RegisterViewModel(apiClient, keyStorage);
        _loginInput = GetControl<TextBox>("LoginInput");
        _passwordInput = GetControl<TextBox>("PasswordInput");
        _keyFolderInput = GetControl<TextBox>("KeyFolderInput");
        _keyFolderInput.Text = keyStorage.DefaultFolderPath;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private T GetControl<T>(string name) where T : Control
    {
        return this.FindControl<T>(name)
            ?? throw new InvalidOperationException(
                $"Не найден элемент интерфейса {name}.");
    }

    private async void BrowseFolderClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            Window? owner = GetOwner();
            if (owner is null)
            {
                throw new InvalidOperationException(
                    "Не удалось определить окно для выбора папки.");
            }

            IReadOnlyList<IStorageFolder> folders = await owner.StorageProvider
                .OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "Выберите папку для ключей",
                    AllowMultiple = false
                });

            if (folders.Count > 0)
            {
                _keyFolderInput.Text = folders[0].Path.LocalPath;
            }
        }
        catch (Exception exception)
        {
            await MessageBoxWindow.ShowAsync(
                GetOwner(),
                "Не удалось выбрать папку",
                exception.Message);
        }
    }

    private async void RegisterClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            _viewModel.Login = _loginInput.Text ?? string.Empty;
            _viewModel.Password = _passwordInput.Text ?? string.Empty;
            _viewModel.KeyFolderPath = _keyFolderInput.Text ?? string.Empty;

            await _viewModel.RegisterAsync();
            await MessageBoxWindow.ShowAsync(
                GetOwner(),
                "Регистрация завершена",
                "Учётная запись создана. Войдите, используя логин и пароль.");
            RegistrationCompleted?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            await MessageBoxWindow.ShowAsync(
                GetOwner(),
                "Регистрация не выполнена",
                exception.Message);
        }
    }

    private void BackClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        BackRequested?.Invoke(this, EventArgs.Empty);
    }

    private Window? GetOwner()
    {
        return TopLevel.GetTopLevel(this) as Window;
    }
}
