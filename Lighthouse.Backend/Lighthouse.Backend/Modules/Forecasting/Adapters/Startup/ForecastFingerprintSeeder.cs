using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Startup
{
    /// <summary>Gives every Portfolio a forecast fingerprint record at start. The fingerprint still lives in the Portfolio column, so there is nothing to copy yet.</summary>
    public sealed class ForecastFingerprintSeeder : ISeeder
    {
        public Task Seed() => Task.CompletedTask;
    }
}
