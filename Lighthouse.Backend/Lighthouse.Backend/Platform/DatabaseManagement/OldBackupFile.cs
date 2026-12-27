using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    internal static class OldBackupFile
    {
        public static void Decrypt(string encryptedPath, string archivePath, string password)
        {
            var key = DeriveKey(password);

            try
            {
                DecryptFile(encryptedPath, archivePath, key);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException(
                    "Failed to decrypt the backup file. The password may be incorrect or the file may be corrupted.", ex);
            }
        }

        private static byte[] DeriveKey(string password)
        {
            var salt = Encoding.UTF8.GetBytes("LighthouseDbBackup");
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        }

        private static void DecryptFile(string inputPath, string outputPath, byte[] key)
        {
            using var aes = Aes.Create();
            aes.Key = key;

            using var inputStream = File.OpenRead(inputPath);

            var iv = new byte[16];
            var bytesRead = inputStream.Read(iv, 0, 16);
            if (bytesRead < 16)
            {
                throw new InvalidOperationException("Invalid backup file: too short to contain encryption header.");
            }

            aes.IV = iv;

            using var cryptoStream = new CryptoStream(inputStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
            using var outputStream = File.Create(outputPath);
            cryptoStream.CopyTo(outputStream);
        }
    }
}
