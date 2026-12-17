using ServerFileProgram.Client.Settings;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using ServerFileProgram.Client.Api;
using ServerFileProgram.Client.ViewModels;
using ServerFileProgram.Client.Cryptography;
using ServerFileProgram.Shared.Authentication;
using ServerFileProgram.Shared.FileOperations;
using ServerFileProgram.Shared.Types;

using ServerFileProgram.Client.Keys;
namespace ServerFileProgram.Client.Views;

public sealed partial class FilesView : UserControl
{
    private readonly ApiClient _apiClient;
    private readonly KeysStorage _keyStorage;
    private readonly FilesViewModel _viewModel;
    private readonly TextBlock _keyFolderLabel;
    private readonly TextBlock _downloadFolderLabel;
    private readonly TextBlock _welcomeLabel;
    private ClientSettings _settings = new()
    {
        DownloadFolderPath = ClientSettings.DefaultDownloadFolderPath
    };

    public event EventHandler? LogoutRequested;

    public FilesView(
        ApiClient apiClient,
        KeysStorage keyStorage,
        string keyFolderPath,
        LoginResponse loginResponse)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        ArgumentNullException.ThrowIfNull(keyStorage);
        ArgumentNullException.ThrowIfNull(keyFolderPath);
        ArgumentNullException.ThrowIfNull(loginResponse);

        InitializeComponent();
        _apiClient = apiClient;
        _keyStorage = keyStorage;
        _viewModel = new FilesViewModel(apiClient, keyFolderPath);
        DataContext = _viewModel;
        _keyFolderLabel = this.FindControl<TextBlock>("KeyFolderLabel")
            ?? throw new InvalidOperationException(
                "Не найдено поле пути к папке ключей.");
        _downloadFolderLabel = this.FindControl<TextBlock>(
            "DownloadFolderLabel")
            ?? throw new InvalidOperationException(
                "Не найдено поле папки скачивания.");
        _welcomeLabel = this.FindControl<TextBlock>("WelcomeLabel")
            ?? throw new InvalidOperationException(
                "Не найдено приветствие пользователя.");
        _welcomeLabel.Text = "Добро пожаловать, " + loginResponse.Login + "!";
        UpdateFolderLabels();
        _ = InitializeAsync();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async Task InitializeAsync()
    {
        try
        {
            bool settingsExist = File.Exists(ClientSettings.SettingsFilePath);
            _settings = await ClientSettings.LoadAsync();
            if (!settingsExist)
            {
                await _settings.SaveAsync();
            }

            Directory.CreateDirectory(_settings.DownloadFolderPath);
            UpdateFolderLabels();
            await _viewModel.RefreshAsync();
        }
        catch (Exception exception)
        {
            await ShowErrorAsync(
                "Не удалось загрузить список файлов",
                exception);
        }
    }

    private void UpdateFolderLabels()
    {
        _keyFolderLabel.Text = "Место хранения ключей: "
            + _viewModel.KeyFolderPath;
        _downloadFolderLabel.Text = "Место сохранения файлов по умолчанию: "
            + _settings.DownloadFolderPath;
    }

    private async void RefreshClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            await _viewModel.RefreshAsync();
        }
        catch (Exception exception)
        {
            await ShowErrorAsync("Список файлов не обновлён", exception);
        }
    }

    private async void UploadClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            UploadWindow uploadWindow = new(
                _apiClient,
                _keyStorage,
                _viewModel.KeyFolderPath);
            Window owner = GetOwner()
                ?? throw new InvalidOperationException(
                    "Не удалось определить главное окно.");
            bool uploaded = await uploadWindow.ShowDialog<bool>(owner);

            if (uploaded)
            {
                try
                {
                    await _viewModel.RefreshAsync();
                }
                catch (Exception exception)
                {
                    await ShowErrorAsync(
                        "Файл загружен, но список не обновлён",
                        exception);
                }
            }
        }
        catch (Exception exception)
        {
            await ShowErrorAsync("Не удалось открыть окно загрузки", exception);
        }
    }

    private async void DownloadClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        byte[]? plaintext = null;
        byte[]? ciphertext = null;

        try
        {
            FileInfoResponse selectedFile = GetSelectedFile();
            DownloadResponse downloaded =
                await _apiClient.DownloadFileAsync(
                selectedFile.FileId);
            FileInfoResponse metadata = downloaded.Metadata;
            if (metadata is null)
            {
                throw new InvalidDataException(
                    "Сервер не вернул метаданные файла.");
            }

            ciphertext = downloaded.Ciphertext;
            if (ciphertext is null)
            {
                throw new InvalidDataException(
                    "Сервер не вернул шифротекст файла.");
            }

            if (!CipherMapper.TryParseAlgorithm(
                metadata.Algorithm,
                out AlgorithmType algorithm)
                || !CipherMapper.TryParseMode(
                    metadata.CipherMode,
                    out ModeType mode)
                || !CipherMapper.TryParsePadding(
                    metadata.PaddingMode,
                    out PaddingType padding))
            {
                throw new InvalidDataException(
                    "Метаданные содержат неизвестные параметры криптографии.");
            }

            string algorithmName = CipherMapper.ToCode(algorithm)
                .ToLowerInvariant();
            byte[] key = await _keyStorage.LoadKeyAsync(
                _viewModel.KeyFolderPath,
                algorithmName,
                metadata.KeySizeBytes);
            try
            {
                FileCipherParameters parameters = new(
                    algorithm,
                    metadata.KeySizeBytes,
                    metadata.Rounds,
                    mode,
                    padding);
                plaintext = FileCipherProcessor.Decrypt(
                    ciphertext,
                    key,
                    parameters,
                    metadata.Iv,
                    metadata.OriginalSizeBytes);
            }
            finally
            {
                System.Security.Cryptography.CryptographicOperations
                    .ZeroMemory(key);
            }

            Window owner = GetOwner()
                ?? throw new InvalidOperationException(
                    "Не удалось определить окно для сохранения файла.");
            Directory.CreateDirectory(_settings.DownloadFolderPath);
            IStorageFolder? downloadFolder = await owner.StorageProvider
                .TryGetFolderFromPathAsync(
                    new Uri(_settings.DownloadFolderPath));
            IStorageFile? outputFile = await owner.StorageProvider
                .SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = "Сохранить расшифрованный файл",
                    SuggestedFileName = metadata.OriginalName,
                    SuggestedStartLocation = downloadFolder,
                    ShowOverwritePrompt = true
                });

            if (outputFile is null)
            {
                return;
            }

            await using Stream outputStream = await outputFile.OpenWriteAsync();
            await outputStream.WriteAsync(plaintext);
            await outputStream.FlushAsync();
            await MessageBoxWindow.ShowAsync(
                owner,
                "Файл сохранён",
                "Файл успешно расшифрован и сохранён.");
        }
        catch (Exception exception)
        {
            await ShowErrorAsync("Скачивание не выполнено", exception);
        }
        finally
        {
            if (plaintext is not null)
            {
                System.Security.Cryptography.CryptographicOperations
                    .ZeroMemory(plaintext);
            }

            if (ciphertext is not null)
            {
                System.Security.Cryptography.CryptographicOperations
                    .ZeroMemory(ciphertext);
            }
        }
    }

    private async void DeleteClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            GetSelectedFile();
            bool confirmed = await MessageBoxWindow.ShowConfirmationAsync(
                GetOwner(),
                "Удаление файла",
                "Удалить выбранный файл с сервера?");

            if (!confirmed)
            {
                return;
            }

            await _viewModel.DeleteSelectedAsync();
        }
        catch (Exception exception)
        {
            await ShowErrorAsync("Удаление не выполнено", exception);
        }
    }

    private async void ChangeFolderClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            Window owner = GetOwner()
                ?? throw new InvalidOperationException(
                    "Не удалось определить главное окно.");
            IReadOnlyList<IStorageFolder> folders = await owner.StorageProvider
                .OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "Выберите новую папку ключей",
                    AllowMultiple = false
                });

            if (folders.Count == 0)
            {
                return;
            }

            string newFolderPath = folders[0].Path.LocalPath;
            await _viewModel.ChangeKeyFolderAsync(
                newFolderPath,
                _keyStorage);
            UpdateFolderLabels();

            await MessageBoxWindow.ShowAsync(
                owner,
                "Папка обновлена",
                "Ключи скопированы, сервер обновлён, старая папка удалена.");
        }
        catch (Exception exception)
        {
            await ShowErrorAsync("Папка ключей не изменена", exception);
        }
    }

    private async void ChangeDownloadFolderClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            Window owner = GetOwner()
                ?? throw new InvalidOperationException(
                    "Не удалось определить главное окно.");
            IReadOnlyList<IStorageFolder> folders = await owner.StorageProvider
                .OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "Выберите папку для скачивания файлов",
                    AllowMultiple = false
                });

            if (folders.Count == 0)
            {
                return;
            }

            string selectedPath = folders[0].Path.LocalPath;
            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                throw new InvalidOperationException(
                    "Выбрана некорректная папка.");
            }

            Directory.CreateDirectory(selectedPath);
            _settings.DownloadFolderPath = Path.GetFullPath(selectedPath);
            await _settings.SaveAsync();
            UpdateFolderLabels();
        }
        catch (Exception exception)
        {
            await ShowErrorAsync(
                "Папка скачивания не изменена",
                exception);
        }
    }

    private void LogoutClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        LogoutRequested?.Invoke(this, EventArgs.Empty);
    }

    private FileInfoResponse GetSelectedFile()
    {
        return _viewModel.SelectedFile
            ?? throw new InvalidOperationException(
                "Сначала выберите файл в списке.");
    }

    private async Task ShowErrorAsync(string title, Exception exception)
    {
        await MessageBoxWindow.ShowAsync(
            GetOwner(),
            title,
            exception.Message);
    }

    private Window? GetOwner()
    {
        return TopLevel.GetTopLevel(this) as Window;
    }
}
