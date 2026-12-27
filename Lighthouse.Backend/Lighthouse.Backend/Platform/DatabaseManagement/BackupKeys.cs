using System.Security.Cryptography;

namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    internal sealed class BackupKeys
    {
        private const int KeyLength = 32;

        private readonly byte[] headerKey;

        private readonly byte[] contentKey;

        private BackupKeys(byte[] headerKey, byte[] contentKey)
        {
            this.headerKey = headerKey;
            this.contentKey = contentKey;
        }

        public ReadOnlySpan<byte> ContentKey => contentKey;

        public static BackupKeys Derive(BackupHeader header, string password)
        {
            var passwordKey = Rfc2898DeriveBytes.Pbkdf2(password, header.Salt, header.Iterations, HashAlgorithmName.SHA256, KeyLength);

            return new BackupKeys(Expand(passwordKey, "Lighthouse backup v1 header"u8), Expand(passwordKey, "Lighthouse backup v1 content"u8));
        }

        public byte[] TagFor(BackupHeader header) => HMACSHA256.HashData(headerKey, header.TaggedBytes);

        public bool Match(BackupHeader header) => CryptographicOperations.FixedTimeEquals(TagFor(header), header.Tag);

        private static byte[] Expand(byte[] passwordKey, ReadOnlySpan<byte> purpose)
        {
            var key = new byte[KeyLength];
            HKDF.Expand(HashAlgorithmName.SHA256, passwordKey, key, purpose);
            return key;
        }
    }
}
