using System.Reflection;
using Npgsql;

namespace ServerFileProgram.Server.Database;

public sealed class DatabaseInitializer : IHostedService
{
    private const string SchemaResourceName =
        "ServerFileProgram.Server.Database.Schema.sql";

    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        NpgsqlDataSource dataSource,
        ILogger<DatabaseInitializer> logger)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(logger);
        _dataSource = dataSource;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using NpgsqlConnection connection =
                await _dataSource.OpenConnectionAsync(cancellationToken);
            await using Stream? schemaStream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream(SchemaResourceName);

            if (schemaStream is null)
            {
                throw new InvalidOperationException(
                    "В сборке отсутствует SQL-схема базы данных.");
            }

            using StreamReader reader = new(schemaStream);
            string schema = await reader.ReadToEndAsync(cancellationToken);

            await using NpgsqlCommand command = new(schema, connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
            _logger.LogInformation("Схема PostgreSQL проверена и готова.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Не удалось инициализировать схему PostgreSQL.");
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
