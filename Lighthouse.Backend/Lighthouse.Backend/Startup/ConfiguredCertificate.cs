using System.Security.Cryptography.X509Certificates;

namespace Lighthouse.Backend.Startup
{
    /// <summary>The certificate file an operator named for HTTPS.</summary>
    public sealed record ConfiguredCertificate(string Path, X509Certificate2 Certificate)
    {
        // A named file that cannot be read stops the start. Falling back to HTTP would send in the open what
        // the operator believes to be encrypted.
        public static ConfiguredCertificate? ReadFrom(IConfiguration settings)
        {
            var path = settings["Certificate:Path"];

            return string.IsNullOrWhiteSpace(path)
                ? null
                : new ConfiguredCertificate(path, X509CertificateLoader.LoadPkcs12FromFile(path, settings["Certificate:Password"]));
        }
    }
}
