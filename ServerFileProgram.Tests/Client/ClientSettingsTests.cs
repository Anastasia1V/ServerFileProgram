using ServerFileProgram.Client.Settings;

namespace ServerFileProgram.Tests.Client;

public sealed class ClientSettingsTests
{
    [Fact]
    public void DefaultDownloadFolderIsInsideServerFileProgram()
    {
        string expected = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "ServerFileProgram",
            "Files");

        Assert.Equal(
            Path.GetFullPath(expected),
            Path.GetFullPath(ClientSettings.DefaultDownloadFolderPath));
    }

    [Fact]
    public async Task SettingsCanBeSavedAndLoaded()
    {
        string temporaryFolder = Path.Combine(
            Path.GetTempPath(),
            "ServerFileProgramSettingsTests",
            Guid.NewGuid().ToString("N"));
        string settingsPath = Path.Combine(
            temporaryFolder,
            "Settings",
            "settings.json");

        try
        {
            ClientSettings settings = new()
            {
                DownloadFolderPath = Path.Combine(
                    temporaryFolder,
                    "Files")
            };
            await settings.SaveAsync(settingsPath);

            ClientSettings loaded = await ClientSettings.LoadAsync(
                settingsPath);
            Assert.Equal(
                Path.GetFullPath(settings.DownloadFolderPath),
                Path.GetFullPath(loaded.DownloadFolderPath));
        }
        finally
        {
            if (Directory.Exists(temporaryFolder))
            {
                Directory.Delete(temporaryFolder, true);
            }
        }
    }
}
