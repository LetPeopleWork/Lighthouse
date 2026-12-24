using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Lighthouse.Backend.Startup
{
    /// <summary>Keys whose private half is public, so a certificate that uses one protects nothing.</summary>
    /// <param name="Fingerprints">SHA-256 of each public key (SubjectPublicKeyInfo), in lower-case hex.</param>
    public sealed record PublishedKeys(IReadOnlyCollection<string> Fingerprints)
    {
        private const string OfTheFormerDefaultCertificate = "2bb74f51993ea525e721e5bfd2d008480ff08d0cd7082a81852eccfa58b35e19";
        private const string OfTheFormerSqliteExample = "d4b7d18b7b78c08f5c40dd9355a50a097d9805691462c79fccf35115d09416db";

        public static readonly PublishedKeys ShippedWithLighthouse = new([OfTheFormerDefaultCertificate, OfTheFormerSqliteExample]);

        public bool IncludeTheKeyOf(X509Certificate2 certificate) =>
            Fingerprints.Contains(Convert.ToHexStringLower(SHA256.HashData(certificate.PublicKey.ExportSubjectPublicKeyInfo())));
    }
}
