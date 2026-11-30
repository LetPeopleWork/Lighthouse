using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    /// <summary>A forecast fingerprint holds the value it was given under its Portfolio, and takes the column of a Portfolio as its new value.</summary>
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

        [Test]
        public void A_fingerprint_that_takes_a_Portfolios_column_holds_the_columns_value_and_keeps_its_Portfolio()
        {
            var fingerprint = ForecastFingerprint.For(8, "inputs-1");

            fingerprint.TakeTheColumnOf(new Portfolio { Id = 8, ForecastInputFingerprint = "inputs-2" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(fingerprint.PortfolioId, Is.EqualTo(8));
                Assert.That(fingerprint.Fingerprint, Is.EqualTo("inputs-2"));
            }
        }
    }
}
