namespace ServerFileProgram.Server.Storage;

public sealed class FilesStorage
{
    private readonly string _rootDirectory;
    private readonly ILogger<FilesStorage> _logger;

    public FilesStorage(
        IConfiguration configuration,
        ILogger<FilesStorage> logger,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(environment);

        string? configuredPath = configuration["FilesStorage:RootPath"];

        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException(
                "Не задан FilesStorage:RootPath.");
        }

        _rootDirectory = Path.GetFullPath(
            Path.Combine(environment.ContentRootPath, configuredPath));
        _logger = logger;
    }

    public async Task<string> SaveAsync(
        Guid fileId,
        byte[] ciphertext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        string path = Path.Combine(_rootDirectory, $"{fileId:N}.bin");

        try
        {
            await Task.Run(
                () => Directory.CreateDirectory(_rootDirectory),
                cancellationToken);

            await using FileStream stream = new(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            await stream.WriteAsync(ciphertext, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            return Path.GetFullPath(path);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Не удалось сохранить шифротекст {FileId}.",
                fileId);
            await TryDeleteAsync(path, CancellationToken.None);
            throw;
        }
    }

    public async Task<byte[]> ReadAsync(
        string storagePath,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(storagePath);
        string fullPath = GetPathInsideStorage(storagePath);

        try
        {
            return await File.ReadAllBytesAsync(fullPath, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Не удалось прочитать файл из хранилища.");
            throw;
        }
    }

    public async Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(storagePath);
        string fullPath = GetPathInsideStorage(storagePath);

        await TryDeleteAsync(fullPath, cancellationToken);
    }

    private async Task TryDeleteAsync(
        string path,
        CancellationToken cancellationToken)
    {
        try
        {
            // File.Delete has no asynchronous BCL overload. Run its blocking
            // operation on the thread pool instead of blocking the request
            // thread.
            await Task.Run(
                () => File.Delete(path),
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Не удалось удалить файл из хранилища.");
            throw;
        }
    }

    private string GetPathInsideStorage(string storagePath)
    {
        ArgumentNullException.ThrowIfNull(storagePath);
        string fullPath = Path.GetFullPath(storagePath);
        string relativePath = Path.GetRelativePath(
            _rootDirectory,
            fullPath);

        if (Path.IsPathRooted(relativePath)
            || relativePath == ".."
            || relativePath.StartsWith(
                ".." + Path.DirectorySeparatorChar,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Путь к файлу выходит за пределы хранилища.");
        }

        return fullPath;
    }
}
