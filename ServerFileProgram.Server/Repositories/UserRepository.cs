using Npgsql;
using NpgsqlTypes;
using ServerFileProgram.Server.Records;

namespace ServerFileProgram.Server.Repositories;

public sealed class UserRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public UserRepository(NpgsqlDataSource dataSource)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        _dataSource = dataSource;
    }

    public async Task<UserRecord?> FindByLoginAsync(
        string login,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(login);

        const string sql = """
            SELECT user_id, login, password_hash, password_salt,
                   user_keys_path, created_at
            FROM app_users
            WHERE login = @login;
            """;

        try
        {
            await using NpgsqlConnection connection =
                await _dataSource.OpenConnectionAsync(cancellationToken);
            await using NpgsqlCommand command = new(sql, connection);
            command.Parameters.AddWithValue("login", login);

            await using NpgsqlDataReader reader =
                await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new UserRecord(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetFieldValue<byte[]>(2),
                reader.GetFieldValue<byte[]>(3),
                reader.GetString(4),
                reader.GetFieldValue<DateTimeOffset>(5));
        }
        catch (NpgsqlException)
        {
            throw;
        }
    }

    public async Task<bool> CreateAsync(
        Guid userId,
        string login,
        byte[] passwordHash,
        byte[] passwordSalt,
        string userKeysPath,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(login);
        ArgumentNullException.ThrowIfNull(passwordHash);
        ArgumentNullException.ThrowIfNull(passwordSalt);
        ArgumentNullException.ThrowIfNull(userKeysPath);

        const string sql = """
            INSERT INTO app_users
            (
                user_id, login, password_hash, password_salt,
                user_keys_path, created_at
            )
            VALUES
            (
                @user_id, @login, @password_hash, @password_salt,
                @user_keys_path, @created_at
            );
            """;

        try
        {
            await using NpgsqlConnection connection =
                await _dataSource.OpenConnectionAsync(cancellationToken);
            await using NpgsqlCommand command = new(sql, connection);
            command.Parameters.AddWithValue("user_id", userId);
            command.Parameters.AddWithValue("login", login);
            command.Parameters.Add("password_hash", NpgsqlDbType.Bytea)
                .Value = passwordHash;
            command.Parameters.Add("password_salt", NpgsqlDbType.Bytea)
                .Value = passwordSalt;
            command.Parameters.AddWithValue("user_keys_path", userKeysPath);
            command.Parameters.AddWithValue("created_at", createdAt);

            await command.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            return false;
        }
    }

    public async Task<bool> UpdateKeyFolderAsync(
        Guid userId,
        string userKeysPath,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(userKeysPath);

        const string sql = """
            UPDATE app_users
            SET user_keys_path = @user_keys_path
            WHERE user_id = @user_id;
            """;

        await using NpgsqlConnection connection =
            await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("user_keys_path", userKeysPath);
        command.Parameters.AddWithValue("user_id", userId);

        int affectedRows = await command.ExecuteNonQueryAsync(
            cancellationToken);
        return affectedRows == 1;
    }
}
