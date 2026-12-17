namespace ServerFileProgram.Shared.Authentication;

public sealed class LoginRequest
{
	public string? Login { get; set; }
	public string? Password { get; set; }
}
