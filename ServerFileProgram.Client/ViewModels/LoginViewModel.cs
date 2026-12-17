using ServerFileProgram.Client.Api;
using ServerFileProgram.Shared.Authentication;

namespace ServerFileProgram.Client.ViewModels;

public sealed class LoginViewModel : ViewModelBase
{
    private readonly ApiClient _apiClient;
    private string _login = string.Empty;
    private string _password = string.Empty;

    public LoginViewModel(ApiClient apiClient)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        _apiClient = apiClient;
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

    public Task<LoginResponse> LoginAsync(
        CancellationToken cancellationToken = default)
    {
        return _apiClient.LoginAsync(
            new LoginRequest
            {
                Login = Login,
                Password = Password
            },
            cancellationToken);
    }
}
