using System.Security.Claims;

namespace ServerFileProgram.Server.Authentication;

public static class CurrentUser
{
    public static bool TryGetUserId(
        ClaimsPrincipal principal,
        out Guid userId)
    {
        ArgumentNullException.ThrowIfNull(principal);
        userId = Guid.Empty;
        string? value = principal.FindFirstValue("user_id");

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return Guid.TryParse(value, out userId);
    }
}
