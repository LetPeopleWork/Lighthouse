using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Lighthouse.Backend.Startup;
using Microsoft.Extensions.Configuration;

namespace Lighthouse.Backend.Tests.Startup
{
    /// <summary>
    /// Addresses named both as endpoints of the web server and as urls or ports. The web server opens only one
    /// of the two places, and only what it opens decides whether HTTPS is on and which certificate answers.
    /// </summary>
    [TestFixture]
    public class PreferredAddressesTest
    {
        private static readonly (string, string) AnHttpEndpoint = ("Kestrel:Endpoints:Web:Url", "http://localhost:8080");
        private static readonly (string, string) AnHttpsEndpoint = ("Kestrel:Endpoints:Secure:Url", "https://localhost:8443");
        private static readonly (string, string) ItsOwnCertificate = ("Kestrel:Endpoints:Secure:Certificate:Path", "own.pfx");
        private static readonly (string, string) AnHttpUrl = ("urls", "http://localhost:9080");
        private static readonly (string, string) AnHttpsUrl = ("urls", "https://localhost:9443");
        private static readonly (string, string) AnHttpsPort = ("https_ports", "9443");

        private static IEnumerable<TestCaseData> PlacesAndWhetherHttpsOpens()
        {
            yield return Case("the urls are preferred", "true", true, AnHttpEndpoint, AnHttpsUrl);
            yield return Case("the urls are preferred, written as 1", "1", true, AnHttpEndpoint, AnHttpsUrl);
            yield return Case("the ports are preferred", "true", true, AnHttpEndpoint, AnHttpsPort);
            yield return Case("urls without HTTPS are preferred", "true", false, AnHttpsEndpoint, AnHttpUrl);
            yield return Case("urls are preferred but there are none", "true", true, AnHttpsEndpoint);
            yield return Case("the endpoints are preferred", "false", false, AnHttpEndpoint, AnHttpsUrl);
        }

        [TestCaseSource(nameof(PlacesAndWhetherHttpsOpens))]
        public void ACertificateWithAPublishedKey_IsReportedExactlyWhenAnOpenAddressUsesIt(
            string preferUrls, bool httpsOpens, (string, string)[] addresses)
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var now = DateTimeOffset.UtcNow;
            using var published = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256)
                .CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
            var fingerprint = Convert.ToHexStringLower(SHA256.HashData(key.ExportSubjectPublicKeyInfo()));

            var posture = HttpsPosture.Decide(
                Configured(preferUrls, addresses), published, new PublishedKeys([fingerprint]), () => null, isDevelopment: false);

            Assert.That((posture as HttpsPosture.On)?.ProtectsNothing, Is.EqualTo(httpsOpens));
        }

        [Test]
        public void PreferredUrlsWithoutACertificate_TurnHttpsOffAlthoughAnUnusedEndpointHasOne()
        {
            var posture = HttpsPosture.Decide(
                Configured("true", [AnHttpsEndpoint, ItsOwnCertificate, AnHttpsUrl]), null, new PublishedKeys([]), () => null, isDevelopment: false);

            Assert.That(posture, Is.InstanceOf<HttpsPosture.Off>(), "No HTTPS address opens, so the log must say that HTTPS is off.");
        }

        private static TestCaseData Case(string name, string preferUrls, bool httpsOpens, params (string, string)[] addresses) =>
            new TestCaseData(preferUrls, httpsOpens, addresses).SetArgDisplayNames(name);

        private static ConfiguredAddresses Configured(string preferUrls, (string Name, string Value)[] addresses) =>
            new(new ConfigurationBuilder()
                .AddInMemoryCollection([
                    KeyValuePair.Create("preferHostingUrls", (string?)preferUrls),
                    .. addresses.Select(address => KeyValuePair.Create(address.Name, (string?)address.Value)),
                ])
                .Build());
    }
}
