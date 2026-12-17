using System.Security.Cryptography;
using System.Text;

namespace ServerFileProgram.Server.Authentication;

public sealed class PasswordHasher
{
    // OWASP Password Storage Cheat Sheet: PBKDF2-HMAC-SHA256, 600,000.
    private const int IterationCount = 600_000;
    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;

    public (byte[] Hash, byte[] Salt) CreateHash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        try
        {
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                passwordBytes,
                salt,
                IterationCount,
                HashAlgorithmName.SHA256,
                HashSizeBytes);
            return (hash, salt);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    public bool Verify(
        string password,
        byte[] expectedHash,
        byte[] salt)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(expectedHash);
        ArgumentNullException.ThrowIfNull(salt);

        if (expectedHash.Length != HashSizeBytes
            || salt.Length != SaltSizeBytes)
        {
            return false;
        }

        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        try
        {
            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                passwordBytes,
                salt,
                IterationCount,
                HashAlgorithmName.SHA256,
                HashSizeBytes);

            bool hashesMatch = CryptographicOperations.FixedTimeEquals(
                actualHash,
                expectedHash);
            CryptographicOperations.ZeroMemory(actualHash);
            return hashesMatch;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }
}
