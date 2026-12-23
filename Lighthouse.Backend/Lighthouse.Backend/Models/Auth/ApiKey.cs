using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Models.Auth
{
    public class ApiKey : IConcurrencyTokenEntity
    {
        private const int SaltByteLength = 16;

        private const int SlowHashByteLength = 32;

        private const int SlowHashIterations = 100_000;

        public int Id { get; set; }

        public Guid ConcurrencyToken { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string KeyHash { get; set; } = string.Empty;

        public string Salt { get; set; } = string.Empty;

        public string CreatedByUser { get; set; } = string.Empty;

        public int? OwnerUserProfileId { get; set; }

        public string? OwnerSubject { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? LastUsedAt { get; set; }

        public void ProtectWith(string keyText)
        {
            Salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(SaltByteLength));
            KeyHash = SlowHashOf(keyText);
        }

        public bool IsOpenedBySlowCheck(string keyText) => AreTheSame(SlowHashOf(keyText), KeyHash);

        private string SlowHashOf(string keyText)
        {
            return Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(keyText),
                Convert.FromBase64String(Salt),
                SlowHashIterations,
                HashAlgorithmName.SHA256,
                SlowHashByteLength));
        }

        // Takes the same time wherever the two differ, so the answer time tells nothing about the stored hash.
        private static bool AreTheSame(string hash, string storedHash)
            => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(hash), Encoding.UTF8.GetBytes(storedHash));
    }
}
