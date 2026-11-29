using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>Keeps each Portfolio's forecast input fingerprint in the Portfolio's own column.</summary>
    public sealed class ForecastInputFingerprintStore(LighthouseAppContext context, IPortfolioRepository portfolioRepository) : IForecastInputFingerprintStore
    {
        public Task<string?> Read(UnitId portfolio, CancellationToken cancellationToken)
            => context.Portfolios.AsNoTracking()
                .Where(candidate => candidate.Id == portfolio.Number)
                .Select(candidate => candidate.ForecastInputFingerprint)
                .SingleOrDefaultAsync(cancellationToken);

        public Task<bool> TrySet(UnitId portfolio, string? readAtGather, string fresh, CancellationToken cancellationToken)
            => portfolioRepository.TryRecordForecastInputs(portfolio.Number, readAtGather, fresh, cancellationToken);

        public Task<string?> TryMarkRunning(UnitId portfolio, string? readAtGather, CancellationToken cancellationToken)
            => portfolioRepository.TryMarkForecastRunning(portfolio.Number, readAtGather, cancellationToken);

        public Task Invalidate(IReadOnlyCollection<UnitId> portfolios, CancellationToken cancellationToken)
            => portfolioRepository.ForgetForecastInputs([.. portfolios.Select(portfolio => portfolio.Number)], cancellationToken);

        public Task InvalidateAll(CancellationToken cancellationToken)
            => portfolioRepository.ForgetAllForecastInputs(cancellationToken);
    }
}
