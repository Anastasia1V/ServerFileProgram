namespace ServerFileProgram.Server.Records;

public sealed record UserRecord(
    Guid UserId,
    string Login,
    byte[] PasswordHash,
    byte[] PasswordSalt,
    string UserKeysPath,
    DateTimeOffset CreatedAt);
