using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ServerFileProgram.Client.Api;
using ServerFileProgram.Client.Keys;
using ServerFileProgram.Client.ViewModels;
using ServerFileProgram.Shared.Authentication;
using ServerFileProgram.Shared.FileOperations;
using ServerFileProgram.Shared.UserOperations;
using Xunit;

namespace ServerFileProgram.Tests.Integration;

public sealed class ApiTests
    : IClassFixture<TestPostgreSqlContainer>
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly TestPostgreSqlContainer _database;

    public ApiTests(TestPostgreSqlContainer database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;
    }

    [Fact]
    public async Task UserCanRegisterLoginUploadDownloadAndDeleteOwnFile()
    {
        using TestServerHost testServer = new(_database.ConnectionString);
        using HttpClient client = testServer.CreateClient();

        string firstLogin = "user_" + Guid.NewGuid().ToString("N");
        string secondLogin = "user_" + Guid.NewGuid().ToString("N");
        string password = "Strong_test_password_2026";
        string firstKeyFolder = Path.Combine(
            Path.GetTempPath(),
            "first-client-keys",
            Guid.NewGuid().ToString("N"));
        string secondKeyFolder = Path.Combine(
            Path.GetTempPath(),
            "second-client-keys",
            Guid.NewGuid().ToString("N"));

        using HttpResponseMessage availableLoginCheck =
            await client.GetAsync(
                "auth/check-login?login="
                + Uri.EscapeDataString(firstLogin));
        Assert.Equal(
            HttpStatusCode.NoContent,
            availableLoginCheck.StatusCode);

        using HttpResponseMessage registrationResponse =
            await client.PostAsJsonAsync(
            "auth/register",
            new RegisterRequest
            {
                Login = firstLogin,
                Password = password,
                UserKeysPath = firstKeyFolder
            },
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, registrationResponse.StatusCode);

        using HttpResponseMessage duplicateLoginCheck =
            await client.GetAsync(
                "auth/check-login?login="
                + Uri.EscapeDataString(firstLogin));
        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateLoginCheck.StatusCode);

        string duplicateKeyFolder = Path.Combine(
            Path.GetTempPath(),
            "duplicate-client-keys",
            Guid.NewGuid().ToString("N"));
        using ApiClient registrationApiClient = new(client);
        RegisterViewModel registrationViewModel = new(
            registrationApiClient,
            new KeysStorage())
        {
            Login = firstLogin,
            Password = password,
            KeyFolderPath = duplicateKeyFolder
        };

        HttpRequestException duplicateRegistrationException =
            await Assert.ThrowsAsync<HttpRequestException>(
                () => registrationViewModel.RegisterAsync());

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateRegistrationException.StatusCode!.Value);
        Assert.Equal(
            "Пользователь с таким логином уже существует.",
            duplicateRegistrationException.Message);
        Assert.False(Directory.Exists(duplicateKeyFolder));

        using HttpResponseMessage invalidLoginCheck =
            await client.GetAsync("auth/check-login?login=ab");
        Assert.Equal(
            HttpStatusCode.BadRequest,
            invalidLoginCheck.StatusCode);

        using HttpResponseMessage duplicateResponse =
            await client.PostAsJsonAsync(
            "auth/register",
            new RegisterRequest
            {
                Login = firstLogin,
                Password = password,
                UserKeysPath = firstKeyFolder
            },
            JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        LoginResponse firstLoginResult = await LoginAsync(
            client,
            firstLogin,
            password);
        string firstToken = firstLoginResult.AccessToken;

        using HttpRequestMessage emptyListMessage = CreateAuthorizedRequest(
            HttpMethod.Get,
            "files",
            firstLoginResult.AccessToken);
        using HttpResponseMessage emptyListResponse = await client.SendAsync(
            emptyListMessage);
        Assert.Equal(HttpStatusCode.OK, emptyListResponse.StatusCode);
        FileInfoResponse[] emptyFiles =
            await ReadBodyAsync<FileInfoResponse[]>(emptyListResponse);
        Assert.Empty(emptyFiles);

        using HttpResponseMessage secondRegistration =
            await client.PostAsJsonAsync(
            "auth/register",
            new RegisterRequest
            {
                Login = secondLogin,
                Password = password,
                UserKeysPath = secondKeyFolder
            },
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, secondRegistration.StatusCode);

        LoginResponse secondLoginResult = await LoginAsync(
            client,
            secondLogin,
            password);

        byte[] ciphertext = Enumerable.Range(1, 16)
            .Select(value => (byte)value)
            .ToArray();
        byte[] iv = Enumerable.Range(1, 16)
            .Select(value => (byte)(value + 32))
            .ToArray();
        UploadRequest uploadRequest = new()
        {
            OriginalName = "sample.bin",
            OriginalSizeBytes = 5,
            CiphertextSizeBytes = ciphertext.LongLength,
            Algorithm = "RC6",
            KeySizeBytes = 16,
            Rounds = 20,
            CipherMode = "CBC",
            PaddingMode = "ZEROS",
            Iv = iv,
            Ciphertext = ciphertext
        };

        using HttpRequestMessage uploadMessage = CreateAuthorizedRequest(
            HttpMethod.Post,
            "files",
            firstToken);
        uploadMessage.Content = JsonContent.Create(
            uploadRequest,
            options: JsonOptions);
        using HttpResponseMessage uploadResponse = await client.SendAsync(
            uploadMessage);
        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);

        UploadResponse uploadResult =
            await ReadBodyAsync<UploadResponse>(
            uploadResponse);

        using HttpRequestMessage listMessage = CreateAuthorizedRequest(
            HttpMethod.Get,
            "files",
            firstToken);
        using HttpResponseMessage listResponse = await client.SendAsync(
            listMessage);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        FileInfoResponse[] listedFiles =
            await ReadBodyAsync<FileInfoResponse[]>(listResponse);
        FileInfoResponse fileMetadata = Assert.Single(listedFiles);

        Assert.Equal(uploadResult.FileId, fileMetadata.FileId);
        Assert.Equal(5, fileMetadata.OriginalSizeBytes);
        Assert.Equal(16, fileMetadata.CiphertextSizeBytes);

        using HttpRequestMessage downloadMessage = CreateAuthorizedRequest(
            HttpMethod.Get,
            $"files/{uploadResult.FileId}",
            firstToken);
        using HttpResponseMessage downloadResponse = await client.SendAsync(
            downloadMessage);
        Assert.Equal(HttpStatusCode.OK, downloadResponse.StatusCode);
        DownloadResponse downloaded =
            await ReadBodyAsync<DownloadResponse>(downloadResponse);

        Assert.Equal(ciphertext, downloaded.Ciphertext);
        Assert.Equal(5, downloaded.Metadata.OriginalSizeBytes);
        Assert.Equal(16, downloaded.Metadata.CiphertextSizeBytes);

        using HttpRequestMessage otherUserDownload = CreateAuthorizedRequest(
            HttpMethod.Get,
            $"files/{uploadResult.FileId}",
            secondLoginResult.AccessToken);
        using HttpResponseMessage otherUserDownloadResponse =
            await client.SendAsync(otherUserDownload);
        Assert.Equal(
            HttpStatusCode.NotFound,
            otherUserDownloadResponse.StatusCode);

        using HttpRequestMessage otherUserDelete = CreateAuthorizedRequest(
            HttpMethod.Delete,
            $"files/{uploadResult.FileId}",
            secondLoginResult.AccessToken);
        using HttpResponseMessage otherUserDeleteResponse =
            await client.SendAsync(otherUserDelete);
        Assert.Equal(
            HttpStatusCode.NotFound,
            otherUserDeleteResponse.StatusCode);

        string changedKeyFolder = firstKeyFolder + "-changed";
        using HttpRequestMessage changeFolderMessage = CreateAuthorizedRequest(
            HttpMethod.Put,
            "users/me/key-folder",
            firstToken);
        changeFolderMessage.Content = JsonContent.Create(
            new UpdateKeyFolderRequest
            {
                UserKeysPath = changedKeyFolder
            },
            options: JsonOptions);
        using HttpResponseMessage changeFolderResponse = await client.SendAsync(
            changeFolderMessage);
        Assert.Equal(HttpStatusCode.NoContent, changeFolderResponse.StatusCode);

        LoginResponse updatedLoginResult = await LoginAsync(
            client,
            firstLogin,
            password);
        Assert.Equal(changedKeyFolder, updatedLoginResult.UserKeysPath);

        using HttpRequestMessage invalidUploadMessage = CreateAuthorizedRequest(
            HttpMethod.Post,
            "files",
            firstToken);
        invalidUploadMessage.Content = JsonContent.Create(
            new UploadRequest(),
            options: JsonOptions);
        using HttpResponseMessage invalidUploadResponse =
            await client.SendAsync(invalidUploadMessage);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            invalidUploadResponse.StatusCode);

        using HttpRequestMessage deleteMessage = CreateAuthorizedRequest(
            HttpMethod.Delete,
            $"files/{uploadResult.FileId}",
            firstToken);
        using HttpResponseMessage deleteResponse = await client.SendAsync(
            deleteMessage);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using HttpRequestMessage finalListMessage = CreateAuthorizedRequest(
            HttpMethod.Get,
            "files",
            firstToken);
        using HttpResponseMessage finalListResponse = await client.SendAsync(
            finalListMessage);
        FileInfoResponse[] finalFiles =
            await ReadBodyAsync<FileInfoResponse[]>(finalListResponse);
        Assert.Empty(finalFiles);
    }

    private static async Task<LoginResponse> LoginAsync(
        HttpClient client,
        string login,
        string password)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(login);
        ArgumentNullException.ThrowIfNull(password);

        using HttpResponseMessage response = await client.PostAsJsonAsync(
            "auth/login",
            new LoginRequest
            {
                Login = login,
                Password = password
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadBodyAsync<LoginResponse>(response);
    }

    private static HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        string url,
        string token)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(token);

        HttpRequestMessage request = new(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token);
        return request;
    }

    private static async Task<T> ReadBodyAsync<T>(
        HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        T? body = await response.Content.ReadFromJsonAsync<T>(JsonOptions);

        if (body is null)
        {
            throw new InvalidDataException(
                "Интеграционный API-тест получил пустое тело ответа.");
        }

        return body;
    }
}
