using System.Collections.ObjectModel;
using ServerFileProgram.Client.Api;
using ServerFileProgram.Shared.FileOperations;

using ServerFileProgram.Client.Keys;
namespace ServerFileProgram.Client.ViewModels;

public sealed class FilesViewModel : ViewModelBase
{
    private readonly ApiClient _apiClient;
    private string _keyFolderPath;
    private FileInfoResponse? _selectedFile;

    public FilesViewModel(ApiClient apiClient, string keyFolderPath)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        ArgumentNullException.ThrowIfNull(keyFolderPath);
        _apiClient = apiClient;
        _keyFolderPath = keyFolderPath;
    }

    public ObservableCollection<FileInfoResponse> Files { get; } = [];

    public FileInfoResponse? SelectedFile
    {
        get => _selectedFile;
        set
        {
            _selectedFile = value;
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

    public async Task RefreshAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<FileInfoResponse> files =
            await _apiClient.GetFilesAsync(cancellationToken);

        Files.Clear();
        foreach (FileInfoResponse file in files)
        {
            Files.Add(file);
        }

        SelectedFile = null;
    }

    public async Task DeleteSelectedAsync(
        CancellationToken cancellationToken = default)
    {
        FileInfoResponse selectedFile = SelectedFile
            ?? throw new InvalidOperationException(
                "Сначала выберите файл.");

        await _apiClient.DeleteFileAsync(
            selectedFile.FileId,
            cancellationToken);
        await RefreshAsync(cancellationToken);
    }

    public async Task ChangeKeyFolderAsync(
        string newFolderPath,
        KeysStorage keyStorage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(newFolderPath);
        ArgumentNullException.ThrowIfNull(keyStorage);
        KeysStorage.ValidateFolderPath(newFolderPath);

        string oldFolderPath = KeyFolderPath;
        string newFullPath = Path.GetFullPath(newFolderPath);

        await keyStorage.CopyKeyFilesAsync(
            oldFolderPath,
            newFullPath,
            cancellationToken);

        await _apiClient.UpdateKeyFolderAsync(
            newFullPath,
            cancellationToken);

        KeyFolderPath = newFullPath;

        if (Directory.Exists(oldFolderPath)
            && !string.Equals(
                Path.GetFullPath(oldFolderPath),
                newFullPath,
                OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal))
        {
            try
            {
                Directory.Delete(oldFolderPath, true);
            }
            catch (Exception exception)
            {
                throw new IOException(
                    "Путь на сервере обновлён, но старая папка ключей "
                    + "не была удалена. Удалите её вручную.",
                    exception);
            }
        }
    }
}
