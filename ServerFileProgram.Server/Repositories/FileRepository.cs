using Npgsql;
using NpgsqlTypes;
using ServerFileProgram.Server.Records;

namespace ServerFileProgram.Server.Repositories;

public sealed class FileRepository
{
    private const string SelectColumns = """
        SELECT f.file_id, f.owner_id, f.storage_path, f.original_name,
               f.original_size_bytes, f.ciphertext_size_bytes,
               a.code, f.key_size_bytes, f.rounds, m.code, p.code,
               f.iv, f.created_at
        FROM stored_files AS f
        INNER JOIN cipher_algorithms AS a
            ON a.algorithm_id = f.algorithm_id
        INNER JOIN cipher_modes AS m
            ON m.cipher_mode_id = f.cipher_mode_id
        INNER JOIN padding_modes AS p
            ON p.padding_mode_id = f.padding_mode_id
        """;

    private readonly NpgsqlDataSource _dataSource;

    public FileRepository(NpgsqlDataSource dataSource)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<FileRecord>> GetByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        string sql = SelectColumns + "\n" + """
            WHERE f.owner_id = @owner_id
            ORDER BY f.created_at DESC;
            """;

        await using NpgsqlConnection connection =
            await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("owner_id", ownerId);

        await using NpgsqlDataReader reader =
            await command.ExecuteReaderAsync(cancellationToken);
        List<FileRecord> files = [];

        while (await reader.ReadAsync(cancellationToken))
        {
            files.Add(ReadFile(reader));
        }

        return files;
    }

    public async Task<FileRecord?> GetOwnedAsync(
        Guid fileId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        string sql = SelectColumns + "\n" + """
            WHERE f.file_id = @file_id AND f.owner_id = @owner_id;
            """;

        await using NpgsqlConnection connection =
            await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("file_id", fileId);
        command.Parameters.AddWithValue("owner_id", ownerId);

        await using NpgsqlDataReader reader =
            await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ReadFile(reader);
    }

    public async Task CreateAsync(
        FileRecord file,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);

        const string sql = """
            INSERT INTO stored_files
            (
                file_id, owner_id, storage_path, original_name,
                original_size_bytes, ciphertext_size_bytes, algorithm_id,
                key_size_bytes, rounds, cipher_mode_id, padding_mode_id,
                iv, created_at
            )
            VALUES
            (
                @file_id, @owner_id, @storage_path, @original_name,
                @original_size_bytes, @ciphertext_size_bytes,
                (SELECT algorithm_id FROM cipher_algorithms
                 WHERE code = @algorithm),
                @key_size_bytes, @rounds,
                (SELECT cipher_mode_id FROM cipher_modes
                 WHERE code = @cipher_mode),
                (SELECT padding_mode_id FROM padding_modes
                 WHERE code = @padding_mode),
                @iv, @created_at
            );
            """;

        await using NpgsqlConnection connection =
            await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("file_id", file.FileId);
        command.Parameters.AddWithValue("owner_id", file.OwnerId);
        command.Parameters.AddWithValue("storage_path", file.StoragePath);
        command.Parameters.AddWithValue("original_name", file.OriginalName);
        command.Parameters.AddWithValue(
            "original_size_bytes",
            file.OriginalSizeBytes);
        command.Parameters.AddWithValue(
            "ciphertext_size_bytes",
            file.CiphertextSizeBytes);
        command.Parameters.AddWithValue("algorithm", file.Algorithm);
        command.Parameters.AddWithValue(
            "key_size_bytes",
            file.KeySizeBytes);
        command.Parameters.AddWithValue("rounds", file.Rounds);
        command.Parameters.AddWithValue("cipher_mode", file.CipherMode);
        command.Parameters.AddWithValue("padding_mode", file.PaddingMode);
        command.Parameters.Add("iv", NpgsqlDbType.Bytea).Value =
            file.Iv is null ? DBNull.Value : file.Iv;
        command.Parameters.AddWithValue("created_at", file.CreatedAt);

        int affectedRows = await command.ExecuteNonQueryAsync(
            cancellationToken);

        if (affectedRows != 1)
        {
            throw new InvalidOperationException(
                "Не удалось сохранить метаданные файла.");
        }
    }

    public async Task<bool> DeleteOwnedAsync(
        Guid fileId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DELETE FROM stored_files
            WHERE file_id = @file_id AND owner_id = @owner_id;
            """;

        await using NpgsqlConnection connection =
            await _dataSource.OpenConnectionAsync(cancellationToken);
        await using NpgsqlCommand command = new(sql, connection);
        command.Parameters.AddWithValue("file_id", fileId);
        command.Parameters.AddWithValue("owner_id", ownerId);

        int affectedRows = await command.ExecuteNonQueryAsync(
            cancellationToken);
        return affectedRows == 1;
    }

    private static FileRecord ReadFile(NpgsqlDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        byte[]? iv = null;

        if (!reader.IsDBNull(11))
        {
            iv = reader.GetFieldValue<byte[]>(11);
        }

        return new FileRecord(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt64(4),
            reader.GetInt64(5),
            reader.GetString(6),
            reader.GetInt16(7),
            reader.GetInt16(8),
            reader.GetString(9),
            reader.GetString(10),
            iv,
            reader.GetFieldValue<DateTimeOffset>(12));
    }
}
