using System.Security.Claims;
using ServerFileProgram.Server.Authentication;
using ServerFileProgram.Server.Records;
using ServerFileProgram.Server.Repositories;
using ServerFileProgram.Server.Storage;
using ServerFileProgram.Shared;
using ServerFileProgram.Shared.FileOperations;
using ServerFileProgram.Shared.Types;

namespace ServerFileProgram.Server.Endpoints;

public static class FilesEndpoints
{
    private const int BlockSizeBytes = 16;

    public static void MapFilesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        RouteGroupBuilder group = endpoints.MapGroup("/files")
            .RequireAuthorization();

        group.MapGet("", GetFilesAsync);
        group.MapPost("", UploadFileAsync);
        group.MapGet("/{id:guid}", DownloadFileAsync);
        group.MapDelete("/{id:guid}", DeleteFileAsync);
    }

    private static async Task<IResult> GetFilesAsync(
        ClaimsPrincipal principal,
        FileRepository files,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(files);

        if (!CurrentUser.TryGetUserId(principal, out Guid userId))
        {
            return Results.Unauthorized();
        }

        IReadOnlyList<FileRecord> records = await files.GetByOwnerAsync(
            userId,
            cancellationToken);
        FileInfoResponse[] result = records
            .Select(ToResponse)
            .ToArray();

        return Results.Ok(result);
    }

    private static async Task<IResult> UploadFileAsync(
        ClaimsPrincipal principal,
        UploadRequest? request,
        FileRepository files,
        FilesStorage storage,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(loggerFactory);

        if (!CurrentUser.TryGetUserId(principal, out Guid userId))
        {
            return Results.Unauthorized();
        }

        if (request is null)
        {
            return Results.BadRequest(
                new ErrorResponse("Тело запроса отсутствует."));
        }

        if (!TryValidateRequest(request, out string error))
        {
            return Results.BadRequest(new ErrorResponse(error));
        }

        string safeName;
        byte[] ciphertext = request.Ciphertext
            ?? throw new InvalidOperationException(
                "Шифротекст отсутствует после проверки запроса.");
        if (!CipherMapper.TryParseAlgorithm(
            request.Algorithm,
            out AlgorithmType algorithm)
            || !CipherMapper.TryParseMode(
                request.CipherMode,
                out ModeType mode)
            || !CipherMapper.TryParsePadding(
                request.PaddingMode,
                out PaddingType padding))
        {
            return Results.BadRequest(
                new ErrorResponse("Некорректные параметры криптографии."));
        }

        try
        {
            safeName = NormalizeFileName(request.OriginalName ?? string.Empty);
        }
        catch (ArgumentException exception)
        {
            return Results.BadRequest(new ErrorResponse(exception.Message));
        }

        Guid fileId = Guid.NewGuid();
        string storagePath;

        try
        {
            storagePath = await storage.SaveAsync(
                fileId,
                ciphertext,
                cancellationToken);
        }
        catch (IOException)
        {
            return Results.Problem(
                "Не удалось сохранить зашифрованный файл.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Problem(
                "У сервера нет прав на запись в файловое хранилище.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        FileRecord record = new(
            fileId,
            userId,
            storagePath,
            safeName,
            request.OriginalSizeBytes,
            request.CiphertextSizeBytes,
            CipherMapper.ToCode(algorithm),
            request.KeySizeBytes,
            request.Rounds,
            CipherMapper.ToCode(mode),
            CipherMapper.ToCode(padding),
            request.Iv,
            DateTimeOffset.UtcNow);

        try
        {
            await files.CreateAsync(record, cancellationToken);
        }
        catch (Exception exception)
        {
            ILogger logger = loggerFactory.CreateLogger("FileUpload");
            logger.LogError(
                exception,
                "Не удалось сохранить запись о файле {FileId}.",
                fileId);

            try
            {
                await storage.DeleteAsync(storagePath, CancellationToken.None);
            }
            catch (Exception deleteException)
            {
                logger.LogError(
                    deleteException,
                    "Не удалось удалить временный файл {FileId}.",
                    fileId);
            }

            return Results.Problem(
                "Не удалось сохранить метаданные файла.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return Results.Created(
            $"/files/{fileId}",
            new UploadResponse(fileId));
    }

    private static async Task<IResult> DownloadFileAsync(
        Guid id,
        ClaimsPrincipal principal,
        FileRepository files,
        FilesStorage storage,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(storage);

        if (!CurrentUser.TryGetUserId(principal, out Guid userId))
        {
            return Results.Unauthorized();
        }

        FileRecord? record = await files.GetOwnedAsync(
            id,
            userId,
            cancellationToken);

        if (record is null)
        {
            return Results.NotFound();
        }

        byte[] ciphertext;

        try
        {
            ciphertext = await storage.ReadAsync(
                record.StoragePath,
                cancellationToken);
        }
        catch (IOException)
        {
            return Results.Problem(
                "Не удалось прочитать зашифрованный файл.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Problem(
                "У сервера нет прав на чтение файлового хранилища.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        if (ciphertext.LongLength != record.CiphertextSizeBytes)
        {
            return Results.Problem(
                "Размер файла в хранилище не совпадает с метаданными.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return Results.Ok(new DownloadResponse(
            ToResponse(record),
            ciphertext));
    }

    private static async Task<IResult> DeleteFileAsync(
        Guid id,
        ClaimsPrincipal principal,
        FileRepository files,
        FilesStorage storage,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(loggerFactory);

        if (!CurrentUser.TryGetUserId(principal, out Guid userId))
        {
            return Results.Unauthorized();
        }

        FileRecord? record = await files.GetOwnedAsync(
            id,
            userId,
            cancellationToken);

        if (record is null)
        {
            return Results.NotFound();
        }

        bool deleted = await files.DeleteOwnedAsync(
            id,
            userId,
            cancellationToken);

        if (!deleted)
        {
            return Results.NotFound();
        }

        try
        {
            await storage.DeleteAsync(record.StoragePath, cancellationToken);
        }
        catch (Exception exception)
        {
            ILogger logger = loggerFactory.CreateLogger("FileDelete");
            logger.LogError(
                exception,
                "Метаданные удалены, но файл {FileId} остался на диске.",
                id);

            return Results.Problem(
                "Запись удалена, но файл не удалось удалить с диска.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        return Results.NoContent();
    }

    private static bool TryValidateRequest(
        UploadRequest request,
        out string error)
    {
        ArgumentNullException.ThrowIfNull(request);
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(request.OriginalName)
            || request.OriginalName.Length > 255)
        {
            error = "Некорректное имя исходного файла.";
            return false;
        }

        if (request.OriginalSizeBytes < 0
            || request.OriginalSizeBytes > int.MaxValue)
        {
            error = "Исходный размер должен быть от 0 до 2 147 483 647 байт.";
            return false;
        }

        if (request.Ciphertext is null)
        {
            error = "Шифротекст отсутствует.";
            return false;
        }

        if (request.CiphertextSizeBytes != request.Ciphertext.LongLength)
        {
            error = "Размер шифротекста не совпадает с фактическим размером.";
            return false;
        }

        if (request.Ciphertext.Length % BlockSizeBytes != 0)
        {
            error = "Размер шифротекста должен быть кратен 16 байтам.";
            return false;
        }

        if (request.KeySizeBytes != 16
            && request.KeySizeBytes != 24
            && request.KeySizeBytes != 32)
        {
            error = "Длина ключа должна составлять 16, 24 или 32 байта.";
            return false;
        }

        if (!CipherMapper.TryParseAlgorithm(
                request.Algorithm,
                out AlgorithmType algorithm))
        {
            error = "Неизвестный алгоритм шифрования.";
            return false;
        }

        if (!CipherMapper.TryParseMode(
                request.CipherMode,
                out ModeType mode))
        {
            error = "Неизвестный режим шифрования.";
            return false;
        }

        if (!CipherMapper.TryParsePadding(
                request.PaddingMode,
                out PaddingType padding))
        {
            error = "Неизвестная схема набивки.";
            return false;
        }

        if (algorithm == AlgorithmType.Magenta)
        {
            int expectedRounds = request.KeySizeBytes == 32 ? 8 : 6;

            if (request.Rounds != expectedRounds)
            {
                error = "Количество раундов MAGENTA не соответствует ключу.";
                return false;
            }
        }
        else if (request.Rounds < 1 || request.Rounds > 255)
        {
            error = "Количество раундов RC6 должно быть от 1 до 255.";
            return false;
        }

        int expectedIvLength = 0;
        if (mode != ModeType.Ecb)
        {
            expectedIvLength = mode == ModeType.RandomDelta ? 24 : 16;
        }

        if (expectedIvLength == 0)
        {
            if (request.Iv is not null)
            {
                error = "Для режима ECB поле IV должно быть null.";
                return false;
            }
        }
        else if (request.Iv is null
            || request.Iv.Length != expectedIvLength)
        {
            error = "Некорректный размер IV.";
            return false;
        }
        else if (mode == ModeType.RandomDelta
            && (request.Iv[^1] & 1) == 0)
        {
            error = "Дельта Random Delta должна быть нечётной.";
            return false;
        }

        long expectedCiphertextSize = GetExpectedCiphertextSize(
            request.OriginalSizeBytes,
            padding);

        if (request.CiphertextSizeBytes != expectedCiphertextSize)
        {
            error = "Размер шифротекста не согласуется с исходным размером "
                + "и выбранной набивкой.";
            return false;
        }

        return true;
    }

    private static long GetExpectedCiphertextSize(
        long originalSizeBytes,
        PaddingType padding)
    {
        long fullBlocks = originalSizeBytes / BlockSizeBytes;
        long remainder = originalSizeBytes % BlockSizeBytes;

        if (padding == PaddingType.Zeros)
        {
            if (remainder == 0)
            {
                return originalSizeBytes;
            }

            return (fullBlocks + 1) * BlockSizeBytes;
        }

        return (fullBlocks + 1) * BlockSizeBytes;
    }

    private static string NormalizeFileName(string originalName)
    {
        ArgumentNullException.ThrowIfNull(originalName);
        string normalized = originalName.Replace('\\', '/');
        string fileName = Path.GetFileName(normalized);

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("Некорректное имя файла.");
        }

        return fileName;
    }

    private static FileInfoResponse ToResponse(FileRecord file)
    {
        ArgumentNullException.ThrowIfNull(file);

        return new FileInfoResponse(
            file.FileId,
            file.OriginalName,
            file.StoragePath,
            file.OriginalSizeBytes,
            file.CiphertextSizeBytes,
            file.Algorithm,
            file.KeySizeBytes,
            file.Rounds,
            file.CipherMode,
            file.PaddingMode,
            file.Iv,
            file.CreatedAt);
    }

}
