using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Lighthouse.Backend.Startup
{
    /// <summary>The certificate file an operator named for HTTPS.</summary>
    public sealed record ConfiguredCertificate(string Path, X509Certificate2 Certificate)
    {
        private const string FolderOfTheOldDefault = "certs";
        private const string FileOfTheOldDefault = "LighthouseCert.pfx";

        // The settings may come from another operating system, so both count everywhere.
        private static readonly char[] Separators = ['/', '\\'];

        // How .NET marks a wrong password, on every platform. Its text differs per platform and per language.
        private const int WrongPassword = unchecked((int)0x80070056);

        // A named file that cannot be used stops the start. Falling back to HTTP would send in the open what
        // the operator believes to be encrypted.
        public static ConfiguredCertificate? ReadFrom(IConfiguration settings)
        {
            var path = settings["Certificate:Path"];

            if (string.IsNullOrWhiteSpace(path) || ContentOf(path) is not { } content)
            {
                return null;
            }

            var certificate = Open(content, settings["Certificate:Password"], path);

            return certificate.HasPrivateKey
                ? new ConfiguredCertificate(path, certificate)
                : throw Refusal(path, "it holds no private key");
        }

        // Settings kept from an earlier version name the certificate that Lighthouse no longer ships. Nobody
        // chose it, so without its file those settings count as no certificate.
        private static byte[]? ContentOf(string path)
        {
            try
            {
                return File.ReadAllBytes(path);
            }
            catch (Exception nothingThere) when (nothingThere is FileNotFoundException or DirectoryNotFoundException)
            {
                return IsTheOldDefault(path)
                    ? null
                    : throw Refusal(path, $"there is no file at {System.IO.Path.GetFullPath(path)}", nothingThere);
            }
            catch (UnauthorizedAccessException denied)
            {
                throw Refusal(path, Directory.Exists(path)
                    ? "it is a folder, not a file"
                    : "the user that runs Lighthouse has no permission to read the file", denied);
            }
            catch (IOException failed)
            {
                throw Refusal(path, "the file cannot be read, perhaps because another program is using it", failed);
            }
        }

        private static X509Certificate2 Open(byte[] content, string? password, string path)
        {
            try
            {
                return X509CertificateLoader.LoadPkcs12(content, password);
            }
            catch (CryptographicException unusable)
            {
                throw Refusal(path, ReasonFor(unusable, password), unusable);
            }
        }

        private static string ReasonFor(CryptographicException unusable, string? password)
        {
            if (unusable.HResult != WrongPassword)
            {
                return "it is not a certificate in the .pfx format, or the file is damaged";
            }

            return string.IsNullOrEmpty(password)
                ? "it needs a password, and Certificate:Password is not set"
                : "the password in Certificate:Password is wrong";
        }

        private static InvalidOperationException Refusal(string path, string reason, Exception? cause = null) =>
            new($"The certificate {path} cannot be used: {reason}. "
                + "Correct Certificate:Path and Certificate:Password, or remove both to run without HTTPS.", cause);

        private static bool IsTheOldDefault(string path) =>
            path.Split(Separators) is [.., var folder, var file]
            && folder.Equals(FolderOfTheOldDefault, StringComparison.OrdinalIgnoreCase)
            && file.Equals(FileOfTheOldDefault, StringComparison.OrdinalIgnoreCase);
    }
}
