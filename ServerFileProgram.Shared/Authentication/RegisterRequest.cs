namespace ServerFileProgram.Shared.Authentication;

public sealed class RegisterRequest
{
	public string? Login { get; set; }
	public string? Password { get; set; }
	public string? UserKeysPath { get; set; }
}
