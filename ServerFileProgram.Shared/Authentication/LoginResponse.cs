namespace ServerFileProgram.Shared.Authentication;

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string UserKeysPath,
    string Login);
