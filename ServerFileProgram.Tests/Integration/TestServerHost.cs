using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ServerFileProgram.Tests.Integration;

public sealed class TestServerHost : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly string _storagePath;

    public TestServerHost(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        _connectionString = connectionString;
        _storagePath = Path.Combine(
            Path.GetTempPath(),
            "ServerFileProgramTests",
            Guid.NewGuid().ToString("N"));
        
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            _connectionString);
        Environment.SetEnvironmentVariable(
            "Jwt__Issuer",
            "ServerFileProgram.Tests");
        Environment.SetEnvironmentVariable(
            "Jwt__Audience",
            "ServerFileProgram.Tests.Client");
        Environment.SetEnvironmentVariable(
            "Jwt__SigningKey",
            "Test_signing_key_32_bytes_or_longer_123456");
        Environment.SetEnvironmentVariable(
            "Jwt__LifetimeMinutes",
            "60");
        Environment.SetEnvironmentVariable(
            "FilesStorage__RootPath",
            _storagePath);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            Dictionary<string, string?> settings = new()
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString,
                ["Jwt:Issuer"] = "ServerFileProgram.Tests",
                ["Jwt:Audience"] = "ServerFileProgram.Tests.Client",
                ["Jwt:SigningKey"] =
                    "Test_signing_key_32_bytes_or_longer_123456",
                ["Jwt:LifetimeMinutes"] = "60",
                ["FilesStorage:RootPath"] = _storagePath
            };

            configuration.AddInMemoryCollection(settings);
        });
    }
}
