using System.Security.Cryptography;

namespace Deadliner.API.Services;

public class PasswordHasherService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

        public string HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Пароль не может быть пустым", nameof(password));

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"PBKDF2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

        public (bool IsValid, bool NeedsRehash) VerifyPassword(string providedPassword, string storedHashOrPlain)
    {
        if (string.IsNullOrEmpty(providedPassword) || string.IsNullOrEmpty(storedHashOrPlain))
            return (false, false);

        string stored = storedHashOrPlain.Trim();
        string provided = providedPassword.Trim();

        if (stored.StartsWith("PBKDF2$"))
        {
            var parts = stored.Split('$');
            if (parts.Length != 4)
                return (false, false);

            if (!int.TryParse(parts[1], out int iterations))
                return (false, false);

            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expectedHash = Convert.FromBase64String(parts[3]);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                provided,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            bool matches = CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            return (matches, false);
        }

        if (provided == stored)
        {
            return (true, true);
        }

        return (false, false);
    }
}
