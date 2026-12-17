using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ServerFileProgram.Server.Records;
using ServerFileProgram.Shared.Authentication;

namespace ServerFileProgram.Server.Authentication;

public sealed class JwtIssuer
{
    private readonly string _issuer;
    private readonly string _audience;
    private readonly byte[] _signingKey;
    private readonly TimeSpan _lifetime;

    public JwtIssuer(
        string issuer,
        string audience,
        string signingKey,
        int lifetimeMinutes)
    {
        ArgumentNullException.ThrowIfNull(issuer);
        ArgumentNullException.ThrowIfNull(audience);
        ArgumentNullException.ThrowIfNull(signingKey);

        if (string.IsNullOrWhiteSpace(issuer))
        {
            throw new ArgumentException("Issuer не задан.", nameof(issuer));
        }

        if (string.IsNullOrWhiteSpace(audience))
        {
            throw new ArgumentException(
                "Audience не задан.",
                nameof(audience));
        }

        if (Encoding.UTF8.GetByteCount(signingKey) < 32
            || signingKey.Contains("CHANGE_ME", StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "JWT SigningKey должен содержать не менее 32 случайных байт.",
                nameof(signingKey));
        }

        if (lifetimeMinutes < 1 || lifetimeMinutes > 1440)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetimeMinutes));
        }

        _issuer = issuer;
        _audience = audience;
        _signingKey = Encoding.UTF8.GetBytes(signingKey);
        _lifetime = TimeSpan.FromMinutes(lifetimeMinutes);
    }

    public LoginResponse CreateToken(UserRecord user)
    {
        ArgumentNullException.ThrowIfNull(user);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        DateTimeOffset expiresAt = now.Add(_lifetime);

        Claim[] claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new Claim("user_id", user.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Login)
        ];

        SigningCredentials credentials = new(
            new SymmetricSecurityKey(_signingKey),
            SecurityAlgorithms.HmacSha256);
        JwtSecurityToken token = new(
            _issuer,
            _audience,
            claims,
            now.UtcDateTime,
            expiresAt.UtcDateTime,
            credentials);

        string accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new LoginResponse(
            accessToken,
            "Bearer",
            expiresAt,
            user.UserKeysPath,
            user.Login);
    }
}
