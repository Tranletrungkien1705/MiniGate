using System.Security.Cryptography;

namespace MiniGate.Services;

/// <summary>
/// PBKDF2-SHA256 salted password helper with backward-compatible verification for legacy seed/test credentials.
/// </summary>
public static class MgPasswordHelper
{
    private const string Prefix = "PBKDF2$";

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10_000, HashAlgorithmName.SHA256, 32);
        return $"{Prefix}{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string? stored, string? input, string? environment = null)
    {
        if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(input) || MiniGate.Data.TenantContext.IsBlockedSampleKey(input, environment))
            return false;

        if (stored.StartsWith(Prefix, StringComparison.Ordinal))
        {
            var payload = stored[Prefix.Length..];
            var parts = payload.Split('.', 2);
            if (parts.Length != 2) return false;
            try
            {
                var salt = Convert.FromBase64String(parts[0]);
                var expected = Convert.FromBase64String(parts[1]);
                var actual = Rfc2898DeriveBytes.Pbkdf2(input, salt, 10_000, HashAlgorithmName.SHA256, 32);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch
            {
                return false;
            }
        }

        return string.Equals(stored, input, StringComparison.Ordinal);
    }
}
