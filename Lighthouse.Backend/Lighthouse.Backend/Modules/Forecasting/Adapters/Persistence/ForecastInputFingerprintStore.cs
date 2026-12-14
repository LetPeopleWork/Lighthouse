using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>Keeps each Portfolio's forecast input fingerprint in a table of its own, keyed by the Portfolio's id.</summary>
    public sealed class ForecastInputFingerprintStore(LighthouseAppContext context, IOrganisationStructureQuery? structureQuery = null) : IForecastInputFingerprintStore
    {
        private const string ForgottenTokenPrefix = "forgotten:";

        private const string RunningMarkPrefix = "computing:";

        /// <remarks>A Portfolio never forecast has no record yet, which reads as nothing recorded.</remarks>
        public async Task<string?> Read(UnitId portfolio, CancellationToken cancellationToken)
            => await context.ForecastFingerprints.AsNoTracking()
                .Where(held => held.PortfolioId == portfolio.Number)
                .Select(held => held.Fingerprint)
                .SingleOrDefaultAsync(cancellationToken);

        // The stored value has to still be the one this run read, or an invalidation landed in between and must win.
        // EF compares a null read as IS NULL, so a run that read nothing replaces only a record that holds nothing.
        // A first record is an insert that two runs may race for; the key lets one of them in, and a Portfolio that is
        // gone gets none. It goes as one statement rather than through the change tracker, because a run marks before
        // its forecasts are saved and a save here would store them early.
        public async Task<bool> TrySet(UnitId portfolio, string? readAtGather, string fresh, CancellationToken cancellationToken)
        {
            var records = context.ForecastFingerprints.Where(held => held.PortfolioId == portfolio.Number);
            if (await records.AnyAsync(cancellationToken))
            {
                return await records.Where(held => held.Fingerprint == readAtGather)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(held => held.Fingerprint, fresh), cancellationToken) == 1;
            }

            return readAtGather is null && await RecordFirst(portfolio, fresh, await LevelRightAboveTheLeafUnits(cancellationToken), cancellationToken) == 1;
        }

        public async Task<string?> TryMarkRunning(UnitId portfolio, string? readAtGather, CancellationToken cancellationToken)
        {
            var mark = RunningMarkPrefix + Guid.NewGuid().ToString("N");

            return await TrySet(portfolio, readAtGather, mark, cancellationToken) ? mark : null;
        }

        public async Task Invalidate(IReadOnlyCollection<UnitId> portfolios, CancellationToken cancellationToken)
        {
            var token = AForgottenToken();
            var level = await LevelRightAboveTheLeafUnits(cancellationToken);
            foreach (var portfolio in portfolios)
            {
                await RecordFirst(portfolio, token, level, cancellationToken);
            }

            var ids = portfolios.Select(portfolio => portfolio.Number).ToList();
            await Forget(context.ForecastFingerprints.Where(held => ids.Contains(held.PortfolioId)), token, cancellationToken);
        }

        public async Task InvalidateAll(CancellationToken cancellationToken)
        {
            var token = AForgottenToken();
            if (await LevelRightAboveTheLeafUnits(cancellationToken) is { } level)
            {
                await context.Database.ExecuteSqlAsync(
                    $"INSERT INTO \"ForecastFingerprints\" (\"PortfolioId\", \"PortfolioLevelId\", \"Fingerprint\") SELECT \"Id\", \"LevelId\", {token} FROM \"Units\" WHERE \"LevelId\" = {level.Id} ON CONFLICT (\"PortfolioId\") DO NOTHING",
                    cancellationToken);
            }

            await Forget(context.ForecastFingerprints, token, cancellationToken);
        }

        // Writes only for an upper unit that exists right above the leaf units and holds no record yet; a record already
        // there keeps its value. The unit is found by its number alone, since one counter numbers the units of every level.
        private Task<int> RecordFirst(UnitId portfolio, string fingerprint, LevelId? rightAboveTheLeafUnits, CancellationToken cancellationToken)
            => rightAboveTheLeafUnits is not { } level
                ? Task.FromResult(0)
                : context.Database.ExecuteSqlAsync(
                    $"INSERT INTO \"ForecastFingerprints\" (\"PortfolioId\", \"PortfolioLevelId\", \"Fingerprint\") SELECT \"Id\", \"LevelId\", {fingerprint} FROM \"Units\" WHERE \"LevelId\" = {level.Id} AND \"Id\" = {portfolio.Number} ON CONFLICT (\"PortfolioId\") DO NOTHING",
                    cancellationToken);

        // Built without the structure, only the level above the leaf units exists.
        private async Task<LevelId?> LevelRightAboveTheLeafUnits(CancellationToken cancellationToken)
            => structureQuery is null ? LevelId.Portfolio : (await structureQuery.Structure(cancellationToken)).LevelRightAboveTheLeafUnits;

        // A fresh token rather than null: a forecast that read an earlier invalidation, or read nothing at all, would
        // otherwise still find the value it read and record over this invalidation as though nobody had asked. A
        // Portfolio without a record gets one first, so a run that read nothing cannot insert after the invalidation;
        // the update runs after the insert so that a record a run inserted in between is forgotten too.
        private static Task<int> Forget(IQueryable<ForecastFingerprint> records, string token, CancellationToken cancellationToken)
            => records.ExecuteUpdateAsync(setters => setters.SetProperty(held => held.Fingerprint, token), cancellationToken);

        private static string AForgottenToken() => ForgottenTokenPrefix + Guid.NewGuid().ToString("N");
    }
}
