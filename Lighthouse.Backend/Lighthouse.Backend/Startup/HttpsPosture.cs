using System.Security.Cryptography.X509Certificates;

namespace Lighthouse.Backend.Startup
{
    /// <summary>
    /// Whether Lighthouse answers over HTTPS, and with which certificate. The web server refuses to start
    /// when an HTTPS address has no certificate, so this is decided before it opens any address.
    /// </summary>
    public abstract record HttpsPosture(AddressChange Addresses)
    {
        /// <param name="addresses">The addresses the operator configured.</param>
        /// <param name="ownCertificate">The certificate the operator configured for Lighthouse, if any.</param>
        /// <param name="publishedKeys">Keys that anyone can read.</param>
        /// <param name="findDevelopmentCertificate">
        /// Asked only when the answer matters, so that a start outside development opens no certificate store.
        /// </param>
        /// <param name="isDevelopment">Whether a developer runs Lighthouse on their own machine.</param>
        public static HttpsPosture Decide(
            ConfiguredAddresses addresses,
            X509Certificate2? ownCertificate,
            PublishedKeys publishedKeys,
            Func<X509Certificate2?> findDevelopmentCertificate,
            bool isDevelopment)
        {
            if (ownCertificate is not null)
            {
                var keyIsPublished = publishedKeys.IncludeTheKeyOf(ownCertificate);

                // An update must not open an HTTPS address that nobody asked for with a key anyone can read.
                return addresses.AreNone && !keyIsPublished
                    ? new On(ownCertificate, IsNeeded: true, new AddressChange(HostAddresses.Defaults, null))
                    : new On(ownCertificate, addresses.NeedACertificate, AddressChange.None) { KeyIsPublished = keyIsPublished };
            }

            if (addresses.ShareACertificateOfTheWebServer)
            {
                return new LeftToTheWebServer(AddressChange.None);
            }

            // A development certificate is made for one developer's machine; nobody else can trust it.
            if (isDevelopment && findDevelopmentCertificate() is { } developmentCertificate)
            {
                return new On(developmentCertificate, addresses.NeedACertificate, AddressChange.None);
            }

            var closed = addresses.CloseThoseThatNeedACertificate();

            return addresses.IncludeOneWithItsOwnCertificate ? new LeftToTheWebServer(closed) : new Off(closed);
        }

        public sealed record Off(AddressChange Addresses) : HttpsPosture(Addresses)
        {
            private const string Notice =
                "HTTPS is off because no certificate is configured. Set Certificate:Path to turn it on, "
                + "or put a reverse proxy with HTTPS in front of Lighthouse.";

            private const string NoticeWhenPeopleSignIn = Notice + " Signing in from another machine needs HTTPS.";

            public static string NoticeFor(bool peopleSignIn) => peopleSignIn ? NoticeWhenPeopleSignIn : Notice;
        }

        /// <param name="Certificate">Answers on every HTTPS address that does not bring its own.</param>
        /// <param name="IsNeeded">Whether there is such an address. Without one the certificate is not used.</param>
        /// <param name="Addresses">What must differ from the configured addresses.</param>
        public sealed record On(X509Certificate2 Certificate, bool IsNeeded, AddressChange Addresses) : HttpsPosture(Addresses)
        {
            public const string Warning =
                "HTTPS uses the certificate that earlier versions of Lighthouse shipped. Its private key is public, "
                + "so this connection is not protected. Replace it with your own certificate.";

            public bool KeyIsPublished { get; init; }

            public bool ProtectsNothing => IsNeeded && KeyIsPublished;
        }

        /// <summary>The web server's own settings name the certificates, so it opens HTTPS by itself.</summary>
        public sealed record LeftToTheWebServer(AddressChange Addresses) : HttpsPosture(Addresses);
    }
}
