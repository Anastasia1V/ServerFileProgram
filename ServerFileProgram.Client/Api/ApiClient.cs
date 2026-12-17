using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ServerFileProgram.Shared;
using ServerFileProgram.Shared.Authentication;
using ServerFileProgram.Shared.FileOperations;
using ServerFileProgram.Shared.UserOperations;

namespace ServerFileProgram.Client.Api;

public sealed class ApiClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private string? _accessToken;

    public ApiClient()
    {
        string? configuredUrl = Environment.GetEnvironmentVariable(
            "SERVER_FILE_API_URL");
        string baseUrl = string.IsNullOrWhiteSpace(configuredUrl)
            ? "http://localhost:5000/"
            : configuredUrl;

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out Uri? address))
        {
            throw new InvalidOperationException(
                "Некорректный адрес серверного API.");
        }

        _httpClient = new HttpClient
        {
            BaseAddress = address,
            Timeout = TimeSpan.FromMinutes(5)
        };
        _ownsHttpClient = true;
    }

    public ApiClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);

        if (httpClient.BaseAddress is null)
        {
            throw new ArgumentException(
                "Для API-клиента необходимо задать BaseAddress.",
                nameof(httpClient));
        }

        _httpClient = httpClient;
        _ownsHttpClient = false;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "auth/register",
            request,
            JsonOptions,
            cancellationToken);
        return await ReadResponseAsync<RegisterResponse>(
            response,
            cancellationToken);
    }

    public async Task EnsureLoginAvailableAsync(
        string login,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(login);

        if (string.IsNullOrWhiteSpace(login))
        {
            throw new ArgumentException(
                "Логин не может быть пустым.");
        }

        string requestUrl = "auth/check-login?login="
            + Uri.EscapeDataString(login.Trim());

        using HttpResponseMessage response = await _httpClient.GetAsync(
            requestUrl,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "auth/login",
            request,
            JsonOptions,
            cancellationToken);
        LoginResponse result = await ReadResponseAsync<LoginResponse>(
            response,
            cancellationToken);
        if (string.IsNullOrWhiteSpace(result.AccessToken)
            || string.IsNullOrWhiteSpace(result.TokenType)
            || string.IsNullOrWhiteSpace(result.UserKeysPath)
            || string.IsNullOrWhiteSpace(result.Login))
        {
            throw new InvalidDataException(
                "Ответ сервера на вход содержит неполные данные.");
        }

        _accessToken = result.AccessToken;
        return result;
    }

    public async Task<IReadOnlyList<FileInfoResponse>> GetFilesAsync(
        CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Get,
            "files");
        using HttpResponseMessage response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        FileInfoResponse[] result =
            await ReadResponseAsync<FileInfoResponse[]>(
                response,
                cancellationToken);

        foreach (FileInfoResponse? file in result)
        {
            if (file is null
                || string.IsNullOrWhiteSpace(file.OriginalName)
                || string.IsNullOrWhiteSpace(file.FilePath)
                || string.IsNullOrWhiteSpace(file.Algorithm)
                || string.IsNullOrWhiteSpace(file.CipherMode)
                || string.IsNullOrWhiteSpace(file.PaddingMode))
            {
                throw new InvalidDataException(
                    "Список файлов содержит неполные метаданные.");
            }
        }

        return result;
    }

    public async Task<UploadResponse> UploadFileAsync(
        UploadRequest requestBody,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestBody);

        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Post,
            "files");
        request.Content = JsonContent.Create(requestBody, options: JsonOptions);

        using HttpResponseMessage response = await _httpClient.SendAsync(
            request,
            cancellationToken);
        return await ReadResponseAsync<UploadResponse>(
            response,
            cancellationToken);
    }

    public async Task<DownloadResponse> DownloadFileAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Get,
            $"files/{fileId}");
        using HttpResponseMessage response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        return await ReadResponseAsync<DownloadResponse>(
            response,
            cancellationToken);
    }

    public async Task DeleteFileAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Delete,
            $"files/{fileId}");
        using HttpResponseMessage response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task UpdateKeyFolderAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(path);

        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Put,
            "users/me/key-folder");
        request.Content = JsonContent.Create(
            new UpdateKeyFolderRequest { UserKeysPath = path },
            options: JsonOptions);

        using HttpResponseMessage response = await _httpClient.SendAsync(
            request,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public void Logout()
    {
        _accessToken = null;
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    private HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        string relativeUrl)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(relativeUrl);

        if (string.IsNullOrWhiteSpace(_accessToken))
        {
            throw new InvalidOperationException(
                "Сначала необходимо выполнить вход.");
        }

        HttpRequestMessage request = new(method, relativeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _accessToken);
        return request;
    }

    private static async Task<T> ReadResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);
        await EnsureSuccessAsync(response, cancellationToken);
        T? result = await response.Content.ReadFromJsonAsync<T>(
            JsonOptions,
            cancellationToken);

        if (result is null)
        {
            throw new InvalidDataException(
                "Сервер вернул пустой или некорректный ответ.");
        }

        return result;
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string message = "Сервер отклонил запрос. Код ответа: "
            + (int)response.StatusCode
            + " "
            + response.ReasonPhrase;

        try
        {
            ErrorResponse? error = await response.Content
                .ReadFromJsonAsync<ErrorResponse>(
                    JsonOptions,
                    cancellationToken);
            if (error is not null && !string.IsNullOrWhiteSpace(error.Message))
            {
                message = error.Message;
            }
        }
        catch (JsonException)
        {
        }
        catch (NotSupportedException)
        {
        }

        throw new HttpRequestException(message, null, response.StatusCode);
    }
}
