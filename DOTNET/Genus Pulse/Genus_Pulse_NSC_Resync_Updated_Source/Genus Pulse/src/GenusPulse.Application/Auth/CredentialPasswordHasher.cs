using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace GenusPulse.Application.Auth;

public static class CredentialPasswordHasher
{
    private const string FormatPrefix = "gp-pbkdf2-sha256";
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int MinimumAcceptedIterations = 100_000;
    private const int MaximumAcceptedIterations = 1_000_000;

    public static string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        return string.Join('$',
            FormatPrefix,
            Iterations.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public static bool Verify(string storedCredential, string suppliedPassword, out bool shouldUpgrade)
    {
        ArgumentNullException.ThrowIfNull(storedCredential);
        ArgumentNullException.ThrowIfNull(suppliedPassword);

        shouldUpgrade = false;
        if (!storedCredential.StartsWith(FormatPrefix + "$", StringComparison.Ordinal))
        {
            var legacyMatches = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(storedCredential),
                Encoding.UTF8.GetBytes(suppliedPassword));
            shouldUpgrade = legacyMatches;
            return legacyMatches;
        }

        var parts = storedCredential.Split('$');
        if (parts.Length != 4 ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
            iterations < MinimumAcceptedIterations ||
            iterations > MaximumAcceptedIterations)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedHash = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length != SaltSize || expectedHash.Length != HashSize)
            return false;

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(suppliedPassword),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            HashSize);
        var matches = CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
        shouldUpgrade = matches && iterations < Iterations;
        return matches;
    }
}
