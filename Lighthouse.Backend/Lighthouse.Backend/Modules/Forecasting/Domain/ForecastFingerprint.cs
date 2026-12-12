namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>What a Portfolio's last forecast was computed from, kept by Forecasting under the Portfolio's id.</summary>
    public sealed class ForecastFingerprint
    {
        private ForecastFingerprint()
        {
        }

        public int PortfolioId { get; private set; }

        public string? Fingerprint { get; private set; }

        public static ForecastFingerprint For(int portfolioId, string? fingerprint) => new() { PortfolioId = portfolioId, Fingerprint = fingerprint };
    }
}
