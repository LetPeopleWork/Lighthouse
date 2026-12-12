using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    /// <summary>A forecast fingerprint holds the value it was given under its Portfolio.</summary>
    public class ForecastFingerprintTest
    {
        [Test]
        public void A_fingerprint_holds_its_value_under_the_Portfolio_it_names()
        {
            var fingerprint = ForecastFingerprint.For(8, "inputs-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(fingerprint.PortfolioId, Is.EqualTo(8));
                Assert.That(fingerprint.Fingerprint, Is.EqualTo("inputs-1"));
            }
        }
    }
}
