using Testcontainers.PostgreSql;

namespace ServerFileProgram.Tests.Integration;

public sealed class TestPostgreSqlContainer : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("server_file_program_tests")
            .WithUsername("server_file_user")
            .WithPassword("local_dev_password")
            .WithName("testserverfileprogram-"
                + Guid.NewGuid().ToString("N"))
            .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        try
        {
            await _container.StartAsync();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Не удалось запустить тестовый PostgreSQL. "
                + "Убедитесь, что Docker Desktop запущен.",
                exception);
        }
    }

    public async Task DisposeAsync()
    {
        try
        {
            await _container.DisposeAsync();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Не удалось остановить тестовый PostgreSQL-контейнер.",
                exception);
        }
    }
}
