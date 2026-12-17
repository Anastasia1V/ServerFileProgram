using System.Security.Cryptography;
using System.Text;

namespace ServerFileProgram.Client.Keys;

public sealed class KeysStorage
{
    private const int MinimumKeySizeBytes = 16;
    private const int MaximumKeySizeBytes = 32;
    private const int KeySizeStepBytes = 8;

    private const string NonEmptyFolderMessage =
        "Выберите пустую папку или создайте новую.";

    private static readonly string[] AlgorithmNames =
    [
        "magenta",
        "rc6"
    ];

    public string DefaultFolderPath => Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "ServerFileProgram",
        "Keys");

    public async Task CreateKeyFolderAsync(
        string folderPath,
        CancellationToken cancellationToken = default)
    {
        ValidateEmptyFolderPath(folderPath);

        string fullPath = Path.GetFullPath(folderPath);
        List<string> createdFiles = [];

        try
        {
            Directory.CreateDirectory(fullPath);
            ValidateEmptyFolderPath(fullPath);

            foreach (string algorithmName in AlgorithmNames)
            {
                for (int keySize = MinimumKeySizeBytes;
                     keySize <= MaximumKeySizeBytes;
                     keySize += KeySizeStepBytes)
                {
                    string fileName = GetKeyFileName(
                        algorithmName,
                        keySize);
                    string keyPath = Path.Combine(fullPath, fileName);
                    byte[] key = RandomNumberGenerator.GetBytes(keySize);
                    byte[] keyText = Encoding.ASCII.GetBytes(
                        Convert.ToHexString(key));

                    try
                    {
                        await using FileStream stream = new(
                            keyPath,
                            FileMode.CreateNew,
                            FileAccess.Write,
                            FileShare.None,
                            4096,
                            FileOptions.Asynchronous);

                        createdFiles.Add(keyPath);

                        await stream.WriteAsync(
                            keyText,
                            cancellationToken);
                        await stream.FlushAsync(cancellationToken);
                    }
                    finally
                    {
                        CryptographicOperations.ZeroMemory(key);
                        CryptographicOperations.ZeroMemory(keyText);
                    }
                }
            }
        }
        catch (InvalidOperationException)
        {
            DeleteCreatedFiles(createdFiles);
            throw;
        }
        catch (OperationCanceledException)
        {
            DeleteCreatedFiles(createdFiles);
            throw;
        }
        catch (UnauthorizedAccessException exception)
        {
            DeleteCreatedFiles(createdFiles);

            throw new UnauthorizedAccessException(
                "Нет прав на создание файлов в выбранной папке.",
                exception);
        }
        catch (IOException exception)
        {
            DeleteCreatedFiles(createdFiles);

            throw new IOException(
                "Не удалось сохранить ключи в выбранной папке. "
                + "Проверьте доступность папки и права на запись.",
                exception);
        }
        catch
        {
            DeleteCreatedFiles(createdFiles);
            throw;
        }
    }

    public async Task<byte[]> LoadKeyAsync(
        string folderPath,
        string algorithm,
        int keySizeBytes,
        CancellationToken cancellationToken = default)
    {
        ValidateFolderPath(folderPath);
        ArgumentNullException.ThrowIfNull(algorithm);

        if (keySizeBytes != 16
            && keySizeBytes != 24
            && keySizeBytes != 32)
        {
            throw new ArgumentOutOfRangeException(nameof(keySizeBytes));
        }

        string normalizedAlgorithm = algorithm.ToLowerInvariant();
        if (!AlgorithmNames.Contains(
            normalizedAlgorithm,
            StringComparer.Ordinal))
        {
            throw new ArgumentException(
                "Неизвестный алгоритм шифрования.",
                nameof(algorithm));
        }

        string keyPath = Path.Combine(
            Path.GetFullPath(folderPath),
            GetKeyFileName(normalizedAlgorithm, keySizeBytes));

        string hexadecimalKey;

        try
        {
            hexadecimalKey = await File.ReadAllTextAsync(
                keyPath,
                cancellationToken);
        }
        catch (FileNotFoundException exception)
        {
            throw new FileNotFoundException(
                "Не найден файл выбранного ключа.",
                keyPath,
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new UnauthorizedAccessException(
                "Нет прав на чтение файла ключа.",
                exception);
        }
        catch (IOException exception)
        {
            throw new IOException(
                "Не удалось прочитать файл ключа.",
                exception);
        }

        hexadecimalKey = hexadecimalKey.Trim();

        byte[] key;
        try
        {
            key = Convert.FromHexString(hexadecimalKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException(
                "Файл ключа содержит некорректную hex-строку.",
                exception);
        }

        if (key.Length != keySizeBytes)
        {
            CryptographicOperations.ZeroMemory(key);

            throw new InvalidDataException(
                "Размер ключа в файле не совпадает с параметрами.");
        }

        return key;
    }

    public async Task CopyKeyFilesAsync(
        string sourceFolder,
        string destinationFolder,
        CancellationToken cancellationToken = default)
    {
        ValidateFolderPath(sourceFolder);
        ValidateFolderPath(destinationFolder);

        string sourcePath = Path.GetFullPath(sourceFolder);
        string destinationPath = Path.GetFullPath(destinationFolder);

        if (string.Equals(
            sourcePath,
            destinationPath,
            OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Новая папка должна отличаться от текущей.");
        }

        ValidateEmptyFolderPath(destinationFolder);

        foreach (string fileName in GetAllKeyFileNames())
        {
            string sourceFile = Path.Combine(sourcePath, fileName);

            if (!File.Exists(sourceFile))
            {
                throw new FileNotFoundException(
                    $"Не найден файл ключа {fileName}.",
                    sourceFile);
            }
        }

        List<string> copiedFiles = [];

        try
        {
            Directory.CreateDirectory(destinationPath);
            ValidateEmptyFolderPath(destinationPath);

            foreach (string fileName in GetAllKeyFileNames())
            {
                string sourceFile = Path.Combine(sourcePath, fileName);
                string targetFile = Path.Combine(destinationPath, fileName);
                byte[] keyFileBytes = await File.ReadAllBytesAsync(
                    sourceFile,
                    cancellationToken);

                try
                {
                    await using FileStream targetStream = new(
                        targetFile,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None,
                        4096,
                        FileOptions.Asynchronous);

                    copiedFiles.Add(targetFile);

                    await targetStream.WriteAsync(
                        keyFileBytes,
                        cancellationToken);
                    await targetStream.FlushAsync(cancellationToken);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(keyFileBytes);
                }
            }
        }
        catch (InvalidOperationException)
        {
            DeleteCreatedFiles(copiedFiles);
            throw;
        }
        catch (OperationCanceledException)
        {
            DeleteCreatedFiles(copiedFiles);
            throw;
        }
        catch (UnauthorizedAccessException exception)
        {
            DeleteCreatedFiles(copiedFiles);

            throw new UnauthorizedAccessException(
                "Нет прав для копирования ключей в выбранную папку.",
                exception);
        }
        catch (IOException exception)
        {
            DeleteCreatedFiles(copiedFiles);

            throw new IOException(
                "Не удалось скопировать ключи в выбранную папку.",
                exception);
        }
        catch
        {
            DeleteCreatedFiles(copiedFiles);
            throw;
        }
    }

    public static void ValidateFolderPath(string? folderPath)
    {
        ArgumentNullException.ThrowIfNull(folderPath);

        if (string.IsNullOrWhiteSpace(folderPath))
        {
            throw new ArgumentException(
                "Путь к папке ключей не может быть пустым.",
                nameof(folderPath));
        }

        if (folderPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            throw new ArgumentException(
                "Путь к папке содержит недопустимые символы.",
                nameof(folderPath));
        }

        try
        {
            _ = Path.GetFullPath(folderPath);
        }
        catch (Exception exception) when (
            exception is ArgumentException
            || exception is NotSupportedException
            || exception is PathTooLongException)
        {
            throw new ArgumentException(
                "Путь к папке ключей некорректен.",
                nameof(folderPath),
                exception);
        }
    }

    public static void ValidateEmptyFolderPath(string? folderPath)
    {
        ArgumentNullException.ThrowIfNull(folderPath);
        ValidateFolderPath(folderPath);

        string fullPath = Path.GetFullPath(folderPath!);

        if (File.Exists(fullPath))
        {
            throw new ArgumentException(
                "Выбранный путь указывает на файл, а не на папку.",
                nameof(folderPath));
        }

        if (!Directory.Exists(fullPath))
        {
            return;
        }

        try
        {
            using IEnumerator<string> entries =
                Directory.EnumerateFileSystemEntries(fullPath)
                    .GetEnumerator();

            if (entries.MoveNext())
            {
                throw new InvalidOperationException(
                    NonEmptyFolderMessage);
            }
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new UnauthorizedAccessException(
                "Нет прав для проверки содержимого выбранной папки.",
                exception);
        }
        catch (IOException exception)
        {
            throw new IOException(
                "Не удалось проверить содержимое выбранной папки.",
                exception);
        }
    }

    public static string GetKeyFileName(
        string algorithm,
        int keySizeBytes)
    {
        ArgumentNullException.ThrowIfNull(algorithm);

        return $"{algorithm.ToLowerInvariant()}_{keySizeBytes * 8}.key";
    }

    private static IEnumerable<string> GetAllKeyFileNames()
    {
        foreach (string algorithmName in AlgorithmNames)
        {
            for (int keySize = MinimumKeySizeBytes;
                 keySize <= MaximumKeySizeBytes;
                 keySize += KeySizeStepBytes)
            {
                yield return GetKeyFileName(algorithmName, keySize);
            }
        }
    }

    private static void DeleteCreatedFiles(List<string> filePaths)
    {
        ArgumentNullException.ThrowIfNull(filePaths);

        foreach (string filePath in filePaths)
        {
            try
            {
                File.Delete(filePath);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
