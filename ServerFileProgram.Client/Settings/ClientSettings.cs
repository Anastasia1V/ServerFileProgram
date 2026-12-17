using System.Text.Json;

namespace ServerFileProgram.Client.Settings;

public sealed class ClientSettings
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };

    public string DownloadFolderPath { get; set; } = string.Empty;

    public static string SettingsFilePath
    {
        get
        {
            string localPath = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            string settingsFolder = Path.Combine(
                localPath,
                "ServerFileProgram",
                "Settings");
            return Path.Combine(settingsFolder, "settings.json");
        }
    }

    public static string DefaultDownloadFolderPath
    {
        get
        {
            string localPath = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(
                localPath,
                "ServerFileProgram",
                "Files");
        }
    }

    public static async Task<ClientSettings> LoadAsync(
        string? settingsFilePath = null,
        CancellationToken cancellationToken = default)
    {
        string filePath = settingsFilePath ?? SettingsFilePath;
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        try
        {
            if (!File.Exists(filePath))
            {
                return new ClientSettings
                {
                    DownloadFolderPath = DefaultDownloadFolderPath
                };
            }

            await using FileStream stream = new(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                4096,
                FileOptions.Asynchronous);
            ClientSettings? settings = await JsonSerializer
                .DeserializeAsync<ClientSettings>(
                    stream,
                    JsonOptions,
                    cancellationToken);

            if (settings is null
                || string.IsNullOrWhiteSpace(settings.DownloadFolderPath))
            {
                throw new InvalidDataException(
                    "Файл настроек клиента содержит некорректные данные.");
            }

            return settings;
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "Не удалось прочитать настройки клиента.",
                exception);
        }
        catch (Exception exception) when (
            exception is IOException
            || exception is UnauthorizedAccessException)
        {
            throw new IOException(
                "Не удалось открыть файл настроек клиента.",
                exception);
        }
    }

    public async Task SaveAsync(
        string? settingsFilePath = null,
        CancellationToken cancellationToken = default)
    {
        string filePath = settingsFilePath ?? SettingsFilePath;
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(DownloadFolderPath);
        if (string.IsNullOrWhiteSpace(DownloadFolderPath))
        {
            throw new ArgumentException(
                "Папка скачивания не задана.",
                nameof(DownloadFolderPath));
        }

        string fullPath = Path.GetFullPath(DownloadFolderPath);
        string? directory = Path.GetDirectoryName(filePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException(
                "Не удалось определить папку настроек клиента.");
        }

        try
        {
            Directory.CreateDirectory(directory);
            await using FileStream stream = new(
                filePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.Asynchronous);
            await JsonSerializer.SerializeAsync(
                stream,
                new ClientSettings { DownloadFolderPath = fullPath },
                JsonOptions,
                cancellationToken);
            DownloadFolderPath = fullPath;
        }
        catch (Exception exception) when (
            exception is IOException
            || exception is UnauthorizedAccessException)
        {
            throw new IOException(
                "Не удалось сохранить настройки клиента. "
                + "Проверьте права на запись.",
                exception);
        }
    }
}
