using System.Security.Cryptography.X509Certificates;

namespace Lighthouse.Backend.Startup
{
    /// <summary>The certificate that "dotnet dev-certs https" puts into the user's certificate store.</summary>
    public static class DevelopmentCertificate
    {
        // Marks a certificate as an ASP.NET Core development certificate.
        private const string MarkerExtension = "1.3.6.1.4.1.311.84.1.1";

        public static X509Certificate2? InTheUserStore(DateTimeOffset now)
        {
            using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);

            return NewestUsableIn(store.Certificates, now);
        }

        public static X509Certificate2? NewestUsableIn(X509Certificate2Collection certificates, DateTimeOffset now)
        {
            return certificates
                .Find(X509FindType.FindByExtension, MarkerExtension, validOnly: false)
                .Where(certificate => certificate.HasPrivateKey
                    && certificate.NotBefore <= now.LocalDateTime && now.LocalDateTime <= certificate.NotAfter)
                .MaxBy(certificate => certificate.NotAfter);
        }
    }
}
