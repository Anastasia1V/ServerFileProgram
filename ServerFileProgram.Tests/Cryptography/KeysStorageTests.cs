using System.Security.Cryptography;
using ServerFileProgram.Client.Keys;

namespace ServerFileProgram.Tests.Cryptography;

public sealed class KeysStorageTests
{
    private const string NonEmptyFolderMessage =
        "Выберите пустую папку или создайте новую.";

    private static readonly (
        string FileName,
        int KeySizeBytes)[] KeyFiles =
    [
        ("magenta_128.key", 16),
        ("magenta_192.key", 24),
        ("magenta_256.key", 32),
        ("rc6_128.key", 16),
        ("rc6_192.key", 24),
        ("rc6_256.key", 32)
    ];

    [Fact]
    public async Task KeyFolderContainsSixHexKeyFilesAndCanBeCopied()
    {
        string rootDirectory = CreateTemporaryDirectoryPath();
        string firstFolder = Path.Combine(rootDirectory, "first");
        string secondFolder = Path.Combine(rootDirectory, "second");
        KeysStorage storage = new();

        try
        {
            await storage.CreateKeyFolderAsync(firstFolder);

            Assert.Equal(
                KeyFiles.Length,
                Directory.GetFileSystemEntries(firstFolder).Length);

            foreach ((string fileName, int keySizeBytes) in KeyFiles)
            {
                string keyPath = Path.Combine(firstFolder, fileName);
                Assert.True(File.Exists(keyPath));

                string hexadecimalKey = await File.ReadAllTextAsync(
                    keyPath);
                Assert.Equal(keySizeBytes * 2, hexadecimalKey.Length);

                byte[] key = Convert.FromHexString(hexadecimalKey);
                try
                {
                    Assert.Equal(keySizeBytes, key.Length);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            }

            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => storage.CreateKeyFolderAsync(firstFolder));

            Assert.Equal(NonEmptyFolderMessage, exception.Message);

            byte[] loadedKey = await storage.LoadKeyAsync(
                firstFolder,
                "rc6",
                16);

            try
            {
                Assert.Equal(16, loadedKey.Length);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(loadedKey);
            }

            await storage.CopyKeyFilesAsync(firstFolder, secondFolder);

            foreach (var keyFile in KeyFiles)
            {
                string fileName = keyFile.FileName;
                string sourcePath = Path.Combine(firstFolder, fileName);
                string destinationPath = Path.Combine(
                    secondFolder,
                    fileName);

                Assert.True(File.Exists(destinationPath));

                string sourceContent = await File.ReadAllTextAsync(
                    sourcePath);
                string destinationContent = await File.ReadAllTextAsync(
                    destinationPath);

                Assert.Equal(sourceContent, destinationContent);
            }

            Assert.Equal(
                KeyFiles.Length,
                Directory.GetFileSystemEntries(secondFolder).Length);
        }
        finally
        {
            DeleteTemporaryDirectory(rootDirectory);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CreateKeyFolderRejectsNonEmptyFolder(
        bool containsFile)
    {
        string rootDirectory = CreateTemporaryDirectoryPath();
        string folderPath = Path.Combine(rootDirectory, "keys");
        Directory.CreateDirectory(folderPath);

        string existingFile = Path.Combine(folderPath, "existing.txt");
        string existingDirectory = Path.Combine(folderPath, "existing");

        try
        {
            if (containsFile)
            {
                await File.WriteAllTextAsync(
                    existingFile,
                    "existing content");
            }
            else
            {
                Directory.CreateDirectory(existingDirectory);
            }

            string[] entriesBefore = Directory.GetFileSystemEntries(
                folderPath);
            KeysStorage storage = new();

            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => storage.CreateKeyFolderAsync(folderPath));

            Assert.Equal(NonEmptyFolderMessage, exception.Message);
            Assert.Equal(
                entriesBefore.OrderBy(path => path),
                Directory.GetFileSystemEntries(folderPath)
                    .OrderBy(path => path));

            if (containsFile)
            {
                Assert.Equal(
                    "existing content",
                    await File.ReadAllTextAsync(existingFile));
            }
            else
            {
                Assert.True(Directory.Exists(existingDirectory));
            }
        }
        finally
        {
            DeleteTemporaryDirectory(rootDirectory);
        }
    }

    [Fact]
    public async Task CopyKeyFilesRejectsNonEmptyDestination()
    {
        string rootDirectory = CreateTemporaryDirectoryPath();
        string sourceFolder = Path.Combine(rootDirectory, "source");
        string destinationFolder = Path.Combine(
            rootDirectory,
            "destination");

        Directory.CreateDirectory(destinationFolder);

        string existingFile = Path.Combine(
            destinationFolder,
            "existing.txt");
        await File.WriteAllTextAsync(existingFile, "existing content");

        KeysStorage storage = new();

        try
        {
            await storage.CreateKeyFolderAsync(sourceFolder);

            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => storage.CopyKeyFilesAsync(
                        sourceFolder,
                        destinationFolder));

            Assert.Equal(NonEmptyFolderMessage, exception.Message);
            Assert.Equal(
                "existing content",
                await File.ReadAllTextAsync(existingFile));
            Assert.Single(
                Directory.GetFileSystemEntries(destinationFolder));
        }
        finally
        {
            DeleteTemporaryDirectory(rootDirectory);
        }
    }

    [Fact]
    public void ValidateEmptyFolderPathAcceptsMissingAndEmptyFolders()
    {
        string rootDirectory = CreateTemporaryDirectoryPath();
        string missingFolder = Path.Combine(rootDirectory, "missing");
        string emptyFolder = Path.Combine(rootDirectory, "empty");

        try
        {
            KeysStorage.ValidateEmptyFolderPath(missingFolder);

            Directory.CreateDirectory(emptyFolder);
            KeysStorage.ValidateEmptyFolderPath(emptyFolder);
        }
        finally
        {
            DeleteTemporaryDirectory(rootDirectory);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyKeyFolderPathIsRejected(string folderPath)
    {
        ArgumentNullException.ThrowIfNull(folderPath);

        Assert.Throws<ArgumentException>(() =>
            KeysStorage.ValidateFolderPath(folderPath));
    }

    private static string CreateTemporaryDirectoryPath()
    {
        return Path.Combine(
            Path.GetTempPath(),
            "ServerFileProgramKeyTests",
            Guid.NewGuid().ToString("N"));
    }

    private static void DeleteTemporaryDirectory(string directoryPath)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);

        if (!Directory.Exists(directoryPath))
        {
            return;
        }

        Directory.Delete(directoryPath, true);
    }
}
