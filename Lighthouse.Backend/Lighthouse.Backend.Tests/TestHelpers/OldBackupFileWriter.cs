using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Writes a backup file the way Lighthouse did before backups had a header: 16 random bytes, then the content in
    /// AES-256-CBC under a key every installation derives with the same salt. It calls no product code and takes any
    /// content, so a test can also encrypt something that is no zip.
    /// </summary>
    public static class OldBackupFileWriter
    {
        private const int Iterations = 100_000;

        private const int KeyLength = 32;

        private const int InitialisationVectorLength = 16;

        private static readonly byte[] SaltOfEveryOldBackup = Encoding.UTF8.GetBytes("LighthouseDbBackup");

        public static byte[] Write(byte[] content, string password)
        {
            using var aes = Aes.Create();
            aes.Key = Rfc2898DeriveBytes.Pbkdf2(password, SaltOfEveryOldBackup, Iterations, HashAlgorithmName.SHA256, KeyLength);
            var initialisationVector = RandomNumberGenerator.GetBytes(InitialisationVectorLength);

            return [.. initialisationVector, .. aes.EncryptCbc(content, initialisationVector, PaddingMode.PKCS7)];
        }
    }
}
