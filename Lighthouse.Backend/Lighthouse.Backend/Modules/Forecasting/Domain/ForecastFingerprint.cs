using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>What a Portfolio's last forecast was computed from, kept by Forecasting under the Portfolio's id.</summary>
    public sealed class ForecastFingerprint
    {
        private ForecastFingerprint()
        {
        }

        public int PortfolioId { get; private set; }

        public Portfolio? Portfolio { get; }

        public string? Fingerprint { get; private set; }

        public static ForecastFingerprint For(int portfolioId, string? fingerprint) => new() { PortfolioId = portfolioId, Fingerprint = fingerprint };

        /// <summary>
        /// A rolled-back release recorded and forgot forecast inputs in the Portfolio's column alone, so on the next
        /// start the column is the newer value and the record takes it.
        /// </summary>
        public void TakeTheColumnOf(Portfolio portfolio) => Fingerprint = portfolio.ForecastInputFingerprint;
    }
}
