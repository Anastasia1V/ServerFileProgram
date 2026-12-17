namespace ServerFileProgram.Shared.Authentication;

public sealed record RegisterResponse(
	Guid UserId,
	string Login,
	DateTimeOffset CreatedAt);
