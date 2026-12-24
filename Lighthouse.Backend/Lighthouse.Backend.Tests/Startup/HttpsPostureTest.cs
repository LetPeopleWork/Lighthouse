using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Lighthouse.Backend.Startup;
using Microsoft.Extensions.Configuration;

namespace Lighthouse.Backend.Tests.Startup
{
    /// <summary>
    /// When the ASP.NET development certificate is used. A machine either has one or not, so a test that
    /// starts the web server can never show both.
    /// </summary>
    [TestFixture]
    public class HttpsPostureTest
    {
        private static readonly (string, string)[] AnHttpsAddress = [("urls", "http://localhost:8080;https://localhost:8443")];

        private static readonly PublishedKeys NoPublishedKeys = new([]);

        private X509Certificate2 developmentCertificate = null!;
        private X509Certificate2 ownCertificate = null!;

        [OneTimeSetUp]
        public void MakeTheCertificates()
        {
            developmentCertificate = SelfSigned();
            ownCertificate = SelfSigned();
        }

        [OneTimeTearDown]
        public void DisposeTheCertificates()
        {
            developmentCertificate.Dispose();
            ownCertificate.Dispose();
        }

        [Test]
        public void Development_WithADevelopmentCertificate_UsesIt()
        {
            var posture = HttpsPosture.Decide(Addresses(AnHttpsAddress), null, NoPublishedKeys, () => developmentCertificate, isDevelopment: true);

            Assert.That(CertificateOf(posture), Is.SameAs(developmentCertificate));
        }

        [Test]
        public void Development_WithoutADevelopmentCertificate_TurnsHttpsOff()
        {
            var posture = HttpsPosture.Decide(Addresses(AnHttpsAddress), null, NoPublishedKeys, () => null, isDevelopment: true);

            Assert.That(posture, Is.InstanceOf<HttpsPosture.Off>());
        }

        [Test]
        public void OutsideDevelopment_ADevelopmentCertificateIsNeverUsed()
        {
            var posture = HttpsPosture.Decide(Addresses(AnHttpsAddress), null, NoPublishedKeys, () => developmentCertificate, isDevelopment: false);

            Assert.That(posture, Is.InstanceOf<HttpsPosture.Off>());
        }

        [Test]
        public void Development_AnOwnCertificateGoesBeforeTheDevelopmentCertificate()
        {
            var posture = HttpsPosture.Decide(Addresses(AnHttpsAddress), ownCertificate, NoPublishedKeys, () => developmentCertificate, isDevelopment: true);

            Assert.That(CertificateOf(posture), Is.SameAs(ownCertificate));
        }

        [Test]
        public void Development_ACertificateOfTheWebServerGoesBeforeTheDevelopmentCertificate()
        {
            var addresses = Addresses([.. AnHttpsAddress, ("Kestrel:Certificates:Default:Path", "own.pfx")]);

            var posture = HttpsPosture.Decide(addresses, null, NoPublishedKeys, () => developmentCertificate, isDevelopment: true);

            Assert.That(posture, Is.InstanceOf<HttpsPosture.LeftToTheWebServer>());
        }

        [Test]
        public void Development_ADevelopmentCertificateOpensNoAddressThatWasNotConfigured()
        {
            var posture = HttpsPosture.Decide(Addresses([]), null, NoPublishedKeys, () => developmentCertificate, isDevelopment: true);

            Assert.That(posture.Addresses, Is.EqualTo(AddressChange.None));
        }

        private static X509Certificate2? CertificateOf(HttpsPosture posture) => (posture as HttpsPosture.On)?.Certificate;

        private static ConfiguredAddresses Addresses((string Name, string Value)[] settings) =>
            new(new ConfigurationBuilder()
                .AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Name, (string?)setting.Value)))
                .Build());

        private static X509Certificate2 SelfSigned()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var now = DateTimeOffset.UtcNow;

            return new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256).CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        }
    }
}
