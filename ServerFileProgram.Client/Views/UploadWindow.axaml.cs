using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using ServerFileProgram.Client.Api;
using ServerFileProgram.Client.Cryptography;
using ServerFileProgram.Shared.FileOperations;
using ServerFileProgram.Shared.Types;

using ServerFileProgram.Client.Keys;
namespace ServerFileProgram.Client.Views;

public sealed partial class UploadWindow : Window
{
    private readonly ApiClient _apiClient;
    private readonly KeysStorage _keyStorage;
    private readonly string _keyFolderPath;
    private readonly TextBox _filePathInput;
    private readonly ComboBox _algorithmBox;
    private readonly ComboBox _keySizeBox;
    private readonly TextBox _roundsInput;
    private readonly TextBlock _roundsInfo;
    private readonly ComboBox _modeBox;
    private readonly ComboBox _paddingBox;
    private string? _selectedFilePath;
    private string? _previousAlgorithm;

    public UploadWindow(
        ApiClient apiClient,
        KeysStorage keyStorage,
        string keyFolderPath)
    {
        ArgumentNullException.ThrowIfNull(apiClient);
        ArgumentNullException.ThrowIfNull(keyStorage);
        ArgumentNullException.ThrowIfNull(keyFolderPath);

        InitializeComponent();
        _apiClient = apiClient;
        _keyStorage = keyStorage;
        _keyFolderPath = keyFolderPath;
        _filePathInput = GetControl<TextBox>("FilePathInput");
        _algorithmBox = GetControl<ComboBox>("AlgorithmBox");
        _keySizeBox = GetControl<ComboBox>("KeySizeBox");
        _roundsInput = GetControl<TextBox>("RoundsInput");
        _roundsInfo = GetControl<TextBlock>("RoundsInfo");
        _modeBox = GetControl<ComboBox>("ModeBox");
        _paddingBox = GetControl<ComboBox>("PaddingBox");
        _algorithmBox.SelectionChanged += AlgorithmChanged;
        _keySizeBox.SelectionChanged += KeySizeChanged;
        UpdateRoundInput();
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

    private async void BrowseFileClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            IReadOnlyList<IStorageFile> files = await StorageProvider
                .OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "Выберите файл для шифрования",
                    AllowMultiple = false,
                    FileTypeFilter =
                    [
                        new FilePickerFileType("Все файлы")
                        {
                            Patterns = ["*"]
                        }
                    ]
                });

            if (files.Count == 0)
            {
                return;
            }

            _selectedFilePath = files[0].Path.LocalPath;
            _filePathInput.Text = _selectedFilePath;
        }
        catch (Exception exception)
        {
            await MessageBoxWindow.ShowAsync(
                this,
                "Не удалось выбрать файл",
                exception.Message);
        }
    }

    private void AlgorithmChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        UpdateRoundInput();
    }

    private void KeySizeChanged(
        object? sender,
        SelectionChangedEventArgs e)
    {
        UpdateRoundInput();
    }

    private void UpdateRoundInput()
    {
        string algorithm = GetSelectedText(_algorithmBox);
        bool isMagenta = string.Equals(
            algorithm,
            "MAGENTA",
            StringComparison.OrdinalIgnoreCase);
        int keySize = GetSelectedKeySize();

        if (isMagenta)
        {
            int rounds = FileCipherProcessor.GetMagentaRoundCount(
                keySize);
            _roundsInput.Text = rounds.ToString();
            _roundsInput.IsReadOnly = true;
            _roundsInfo.Text = "MAGENTA: число раундов определяется длиной ключа.";
        }
        else
        {
            if (_previousAlgorithm == "MAGENTA"
                || string.IsNullOrWhiteSpace(_roundsInput.Text)
                || !int.TryParse(_roundsInput.Text, out int rounds)
                || rounds < 1
                || rounds > 255)
            {
                _roundsInput.Text = "20";
            }

            _roundsInput.IsReadOnly = false;
            _roundsInfo.Text = "RC6: от 1 до 255 раундов";
        }

        _previousAlgorithm = algorithm;
    }

    private async void UploadClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        byte[]? plaintext = null;
        byte[]? key = null;
        byte[]? ciphertext = null;

        try
        {
            if (string.IsNullOrWhiteSpace(_selectedFilePath))
            {
                throw new InvalidOperationException(
                    "Сначала выберите исходный файл.");
            }

            string algorithmText = GetSelectedText(_algorithmBox);
            string modeText = GetSelectedText(_modeBox);
            string paddingText = GetSelectedText(_paddingBox);
            int keySizeBytes = GetSelectedKeySize();
            AlgorithmType algorithm = ParseAlgorithm(algorithmText);
            ModeType mode = ParseMode(modeText);
            PaddingType padding = ParsePadding(paddingText);
            int rounds;

            if (algorithm == AlgorithmType.Magenta)
            {
                rounds = FileCipherProcessor.GetMagentaRoundCount(
                    keySizeBytes);
            }
            else if (!int.TryParse(_roundsInput.Text, out rounds)
                || rounds < 1
                || rounds > 255)
            {
                throw new ArgumentException(
                    "RC6: количество раундов должно быть от 1 до 255.");
            }

            plaintext = await File.ReadAllBytesAsync(_selectedFilePath);
            string algorithmName = CipherMapper.ToCode(algorithm)
                .ToLowerInvariant();
            key = await _keyStorage.LoadKeyAsync(
                _keyFolderPath,
                algorithmName,
                keySizeBytes);

            FileCipherParameters parameters = new(
                algorithm,
                keySizeBytes,
                rounds,
                mode,
                padding);
            EncryptionResult encrypted = FileCipherProcessor.Encrypt(
                plaintext,
                key,
                parameters);
            ciphertext = encrypted.Ciphertext;

            FileInfo fileInfo = new(_selectedFilePath);
            UploadRequest request = new()
            {
                OriginalName = fileInfo.Name,
                OriginalSizeBytes = plaintext.LongLength,
                CiphertextSizeBytes = ciphertext.LongLength,
                Algorithm = CipherMapper.ToCode(algorithm),
                KeySizeBytes = keySizeBytes,
                Rounds = rounds,
                CipherMode = CipherMapper.ToCode(mode),
                PaddingMode = CipherMapper.ToCode(padding),
                Iv = encrypted.Iv,
                Ciphertext = ciphertext
            };

            await _apiClient.UploadFileAsync(request);
            await MessageBoxWindow.ShowAsync(
                this,
                "Загрузка завершена",
                "Файл зашифрован и сохранён на сервере.");
            Close(true);
        }
        catch (Exception exception)
        {
            await MessageBoxWindow.ShowAsync(
                this,
                "Загрузка не выполнена",
                exception.Message);
        }
        finally
        {
            if (key is not null)
            {
                System.Security.Cryptography.CryptographicOperations
                    .ZeroMemory(key);
            }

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

    private void CancelClicked(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close(false);
    }

    private static string GetSelectedText(ComboBox comboBox)
    {
        ArgumentNullException.ThrowIfNull(comboBox);

        if (comboBox.SelectedItem is not ComboBoxItem item
            || item.Content is not string value)
        {
            throw new InvalidOperationException(
                "Не выбрано значение параметра шифрования.");
        }

        return value;
    }

    private int GetSelectedKeySize()
    {
        if (_keySizeBox.SelectedItem is not ComboBoxItem item
            || item.Tag is not string value
            || !int.TryParse(value, out int keySize))
        {
            throw new InvalidOperationException(
                "Не выбрана корректная длина ключа.");
        }

        return keySize;
    }

    private static AlgorithmType ParseAlgorithm(string value)
    {
        if (!CipherMapper.TryParseAlgorithm(
            value,
            out AlgorithmType result))
        {
            throw new ArgumentException("Неизвестный алгоритм.");
        }

        return result;
    }

    private static ModeType ParseMode(string value)
    {
        if (!CipherMapper.TryParseMode(value, out ModeType result))
        {
            throw new ArgumentException("Неизвестный режим.");
        }

        return result;
    }

    private static PaddingType ParsePadding(string value)
    {
        if (!CipherMapper.TryParsePadding(value, out PaddingType result))
        {
            throw new ArgumentException("Неизвестный режим набивки.");
        }

        return result;
    }
}
