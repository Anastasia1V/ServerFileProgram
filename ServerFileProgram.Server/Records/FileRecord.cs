namespace ServerFileProgram.Server.Records;

public sealed record FileRecord(
    Guid FileId,
    Guid OwnerId,
    string StoragePath,
    string OriginalName,
    long OriginalSizeBytes,
    long CiphertextSizeBytes,
    string Algorithm,
    int KeySizeBytes,
    int Rounds,
    string CipherMode,
    string PaddingMode,
    byte[]? Iv,
    DateTimeOffset CreatedAt);
