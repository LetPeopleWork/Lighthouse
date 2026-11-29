using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>
    /// Keeps each Portfolio's forecast input fingerprint in a table of its own, keyed by the Portfolio's id, and writes
    /// the Portfolio's column in the same transaction, because the previous release still skips forecasts on the column.
    /// </summary>
    public sealed class ForecastInputFingerprintStore(LighthouseAppContext context) : IForecastInputFingerprintStore
    {
        private const string ForgottenTokenPrefix = "forgotten:";

        private const string RunningMarkPrefix = "computing:";

        /// <remarks>A Portfolio created or imported since the last start has no record yet, so its column answers.</remarks>
        public async Task<string?> Read(UnitId portfolio, CancellationToken cancellationToken)
        {
            if (await context.ForecastFingerprints.AsNoTracking().SingleOrDefaultAsync(held => held.PortfolioId == portfolio.Number, cancellationToken) is { } record)
            {
                return record.Fingerprint;
            }

            return await context.Portfolios.AsNoTracking()
                .Where(candidate => candidate.Id == portfolio.Number)
                .Select(candidate => candidate.ForecastInputFingerprint)
                .SingleOrDefaultAsync(cancellationToken);
        }

        // The stored value has to still be the one this run read, or an invalidation landed in between and must win.
        // EF compares a null read as IS NULL, so a first record only succeeds while nothing is recorded yet.
        public Task<bool> TrySet(UnitId portfolio, string? readAtGather, string fresh, CancellationToken cancellationToken)
            => InOneTransaction(async () =>
            {
                var records = context.ForecastFingerprints.Where(held => held.PortfolioId == portfolio.Number);
                if (await records.AnyAsync(cancellationToken))
                {
                    if (await records.Where(held => held.Fingerprint == readAtGather)
                            .ExecuteUpdateAsync(setters => setters.SetProperty(held => held.Fingerprint, fresh), cancellationToken) != 1)
                    {
                        return false;
                    }

                    await ColumnsOf([portfolio.Number]).ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.ForecastInputFingerprint, fresh), cancellationToken);
                    return true;
                }

                if (await ColumnsOf([portfolio.Number]).Where(candidate => candidate.ForecastInputFingerprint == readAtGather)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.ForecastInputFingerprint, fresh), cancellationToken) != 1)
                {
                    return false;
                }

                await context.Database.ExecuteSqlAsync(
                    $"INSERT INTO \"ForecastFingerprints\" (\"PortfolioId\", \"Fingerprint\") VALUES ({portfolio.Number}, {fresh})", cancellationToken);
                return true;
            }, cancellationToken);

        public async Task<string?> TryMarkRunning(UnitId portfolio, string? readAtGather, CancellationToken cancellationToken)
        {
            var mark = RunningMarkPrefix + Guid.NewGuid().ToString("N");

            return await TrySet(portfolio, readAtGather, mark, cancellationToken) ? mark : null;
        }

        public Task Invalidate(IReadOnlyCollection<UnitId> portfolios, CancellationToken cancellationToken)
        {
            var ids = portfolios.Select(portfolio => portfolio.Number).ToList();
            return Forget(context.ForecastFingerprints.Where(held => ids.Contains(held.PortfolioId)), ColumnsOf(ids), cancellationToken);
        }

        public Task InvalidateAll(CancellationToken cancellationToken)
            => Forget(context.ForecastFingerprints, context.Portfolios, cancellationToken);

        // A fresh token rather than null: a forecast that read an earlier invalidation, or read nothing at all, would
        // otherwise still find the value it read and record over this invalidation as though nobody had asked.
        private Task<bool> Forget(IQueryable<ForecastFingerprint> records, IQueryable<Portfolio> columns, CancellationToken cancellationToken)
        {
            var token = ForgottenTokenPrefix + Guid.NewGuid().ToString("N");

            return InOneTransaction(async () =>
            {
                await records.ExecuteUpdateAsync(setters => setters.SetProperty(held => held.Fingerprint, token), cancellationToken);
                await columns.ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.ForecastInputFingerprint, token), cancellationToken);
                return true;
            }, cancellationToken);
        }

        private IQueryable<Portfolio> ColumnsOf(IReadOnlyCollection<int> ids) => context.Portfolios.Where(candidate => ids.Contains(candidate.Id));

        // A caller that already holds a transaction keeps it, so its commit or rollback covers the record and the column together.
        private async Task<bool> InOneTransaction(Func<Task<bool>> write, CancellationToken cancellationToken)
        {
            if (context.Database.CurrentTransaction is not null)
            {
                return await write();
            }

            var strategy = context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
                var written = await write();
                await transaction.CommitAsync(cancellationToken);
                return written;
            });
        }
    }
}
