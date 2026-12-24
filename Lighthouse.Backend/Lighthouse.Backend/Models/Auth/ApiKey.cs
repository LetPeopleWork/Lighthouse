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

        /// <summary>The ID a key names itself by; empty for a key from before keys had one.</summary>
        public string? PublicId { get; set; }

        /// <summary>The fast hash of the key; empty while only the slow check can tell whether a text opens it.</summary>
        public string? KeyDigest { get; set; }

        public string CreatedByUser { get; set; } = string.Empty;

        public int? OwnerUserProfileId { get; set; }

        public string? OwnerSubject { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? LastUsedAt { get; set; }

        /// <summary>
        /// Takes the ID and the fast hash together, because a key that names an ID is only ever checked by its fast hash.
        /// The slow hash is kept so that an earlier version of Lighthouse can still check the key.
        /// </summary>
        public void ProtectWith(string publicId, string digest, string keyText)
        {
            PublicId = publicId;
            KeyDigest = digest;
            Salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(SaltByteLength));
            KeyHash = SlowHashOf(keyText);
        }

        public bool IsOpenedByDigest(string digest) => KeyDigest is not null && AreTheSame(digest, KeyDigest);

        /// <summary>
        /// Checks the text the slow way and, when it opens this key, keeps its fast hash, so the slow check is paid for only
        /// once. The slow hash stays as it is, because an earlier version of Lighthouse checks the key by it.
        /// </summary>
        public bool TryOpenBySlowCheck(string keyText, string digest)
        {
            if (!NeedsTheSlowCheck || !AreTheSame(SlowHashOf(keyText), KeyHash))
            {
                return false;
            }

            KeyDigest = digest;
            return true;
        }

        /// <summary>A key that names an ID is only ever checked by its fast hash.</summary>
        public bool NeedsTheSlowCheck => PublicId is null && KeyDigest is null;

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
