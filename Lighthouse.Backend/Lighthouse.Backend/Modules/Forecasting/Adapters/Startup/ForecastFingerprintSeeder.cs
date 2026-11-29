using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Startup
{
    /// <summary>
    /// Gives every Portfolio a forecast fingerprint record with the value its column holds, at start. A record whose
    /// column differs was left behind by a rollback to the previous release, which wrote only the column, so it takes it.
    /// </summary>
    public sealed class ForecastFingerprintSeeder(LighthouseAppContext context) : ISeeder
    {
        public async Task Seed()
        {
            var portfolios = await context.Portfolios.AsNoTracking().ToListAsync();
            var held = await context.ForecastFingerprints.ToDictionaryAsync(fingerprint => fingerprint.PortfolioId);

            foreach (var portfolio in portfolios)
            {
                if (held.TryGetValue(portfolio.Id, out var fingerprint))
                {
                    fingerprint.TakeTheColumnOf(portfolio);
                    continue;
                }

                context.ForecastFingerprints.Add(ForecastFingerprint.For(portfolio.Id, portfolio.ForecastInputFingerprint));
            }

            await context.SaveChangesAsync();
        }
    }
}
