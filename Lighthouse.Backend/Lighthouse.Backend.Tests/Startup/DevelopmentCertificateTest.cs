using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Lighthouse.Backend.Startup;

namespace Lighthouse.Backend.Tests.Startup
{
    [TestFixture]
    public class DevelopmentCertificateTest
    {
        private static readonly DateTimeOffset Now = new(2030, 6, 15, 12, 0, 0, TimeSpan.Zero);

        private X509Certificate2Collection store = [];

        [SetUp]
        public void EmptyTheStore()
        {
            store = [];
        }

        [TearDown]
        public void DisposeTheCertificates()
        {
            foreach (var certificate in store)
            {
                certificate.Dispose();
            }
        }

        [TestCase(-20, -10, TestName = "AnExpiredCertificate_IsNotUsed")]
        [TestCase(10, 20, TestName = "ACertificateThatIsNotValidYet_IsNotUsed")]
        public void ACertificateOutsideItsTime_IsNotUsed(int validFromDay, int validToDay)
        {
            Add(validFromDay, validToDay);

            Assert.That(DevelopmentCertificate.NewestUsableIn(store, Now), Is.Null);
        }

        [Test]
        public void ACertificateWithoutItsPrivateKey_IsNotUsed()
        {
            using var complete = Make(-1, 1);
            store.Add(X509CertificateLoader.LoadCertificate(complete.Export(X509ContentType.Cert)));

            Assert.That(DevelopmentCertificate.NewestUsableIn(store, Now), Is.Null);
        }

        [Test]
        public void AnotherCertificateOfTheUser_IsNotUsed()
        {
            store.Add(Make(-1, 1, isForDevelopment: false));

            Assert.That(DevelopmentCertificate.NewestUsableIn(store, Now), Is.Null);
        }

        // In the middle, so that neither the first nor the last one is right by chance.
        [Test]
        public void SeveralUsableCertificates_TheOneThatLastsLongestIsUsed()
        {
            Add(-3, 1);
            var newest = Add(-1, 3);
            Add(-2, 2);

            Assert.That(DevelopmentCertificate.NewestUsableIn(store, Now)?.Thumbprint, Is.EqualTo(newest.Thumbprint));
        }

        private X509Certificate2 Add(int validFromDay, int validToDay)
        {
            var certificate = Make(validFromDay, validToDay);
            store.Add(certificate);

            return certificate;
        }

        private static X509Certificate2 Make(int validFromDay, int validToDay, bool isForDevelopment = true)
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);

            if (isForDevelopment)
            {
                request.CertificateExtensions.Add(new X509Extension("1.3.6.1.4.1.311.84.1.1", [2], critical: false));
            }

            return request.CreateSelfSigned(Now.AddDays(validFromDay), Now.AddDays(validToDay));
        }
    }
}
