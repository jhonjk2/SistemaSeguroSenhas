using System.Security.Cryptography;
using System.Text;
using SistemaSeguroSenhas.Core.Interfaces;

namespace SistemaSeguroSenhas.Infrastructure.Cryptography;

public class HashService : IHashService
{
    private const int SaltSize = 16;       // 128 bits
    private const int HashSize = 32;       // 256 bits
    private const int Iterations = 100000; // 100 mil iterações para dificultar brute-force

    public string GenerateSalt()
    {
        byte[] salt = new byte[SaltSize];
        RandomNumberGenerator.Fill(salt);
        return Convert.ToBase64String(salt);
    }

    public string HashWithSalt(string input, string salt)
    {
        byte[] saltBytes = Convert.FromBase64String(salt);

        // PBKDF2 (Password-Based Key Derivation Function 2) com HMAC-SHA256
        using (var pbkdf2 = new Rfc2898DeriveBytes(input, saltBytes, Iterations, HashAlgorithmName.SHA256))
        {
            byte[] hash = pbkdf2.GetBytes(HashSize);
            return Convert.ToBase64String(hash);
        }
    }

    public bool Verify(string input, string storedHash, string salt)
    {
        string computedHash = HashWithSalt(input, salt);

        // CryptographicOperations.FixedTimeEquals evita ataques de timing attack
        byte[] hashA = Convert.FromBase64String(computedHash);
        byte[] hashB = Convert.FromBase64String(storedHash);

        return CryptographicOperations.FixedTimeEquals(hashA, hashB);
    }
}