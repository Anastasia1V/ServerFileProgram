using ServerFileProgram.Client.Api;
using ServerFileProgram.Client.Keys;
using ServerFileProgram.Shared.Authentication;

namespace ServerFileProgram.Client.ViewModels;

public sealed class RegisterViewModel : ViewModelBase
{
    private readonly ApiClient _apiClient;
    private readonly KeysStorage _keyStorage;
    private string _login = string.Empty;
    private string _password = string.Empty;
    private string _keyFolderPath;

    public RegisterViewModel(
        ApiClient apiClient,
        KeysStorage keyStorage)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        ArgumentNullException.ThrowIfNull(keyStorage);
        _apiClient = apiClient;
        _keyStorage = keyStorage;
        _keyFolderPath = keyStorage.DefaultFolderPath;
    }

    public string Login
    {
        get => _login;
        set
        {
            _login = value;
            OnPropertyChanged();
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            _password = value;
            OnPropertyChanged();
        }
    }

    public string KeyFolderPath
    {
        get => _keyFolderPath;
        set
        {
            _keyFolderPath = value;
            OnPropertyChanged();
        }
    }

    public async Task<RegisterResponse> RegisterAsync(
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(Login))
        {
            throw new ArgumentException(
                "Логин не может быть пустым.");
        }

        string normalizedLogin = Login.Trim();

        if (normalizedLogin.Length < 3
            || normalizedLogin.Length > 64)
        {
            throw new ArgumentException(
                "Логин должен быть от 3 до 64 символов.");
        }

        if (string.IsNullOrEmpty(Password)
            || Password.Length < 8
            || Password.Length > 128)
        {
            throw new ArgumentException(
                "Пароль должен быть от 8 до 128 символов.");
        }

        await _apiClient.EnsureLoginAvailableAsync(
            normalizedLogin,
            cancellationToken);

        KeysStorage.ValidateEmptyFolderPath(KeyFolderPath);
        string fullKeyFolderPath = Path.GetFullPath(KeyFolderPath);

        await _keyStorage.CreateKeyFolderAsync(
            fullKeyFolderPath,
            cancellationToken);

        RegisterRequest request = new()
        {
            Login = normalizedLogin,
            Password = Password,
            UserKeysPath = fullKeyFolderPath
        };

        return await _apiClient.RegisterAsync(request, cancellationToken);
    }
}
