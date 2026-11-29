using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// Holds what each Portfolio's last forecast was computed from, so a refresh with unchanged inputs can skip the
    /// forecast. Every write is a compare-and-set against the value the forecast read when it gathered its inputs.
    /// </summary>
    public interface IForecastInputFingerprintStore
    {
        Task<string?> Read(UnitId portfolio, CancellationToken cancellationToken);

        Task<bool> TrySet(UnitId portfolio, string? readAtGather, string fresh, CancellationToken cancellationToken);

        Task<string?> TryMarkRunning(UnitId portfolio, string? readAtGather, CancellationToken cancellationToken);

        Task Invalidate(IReadOnlyCollection<UnitId> portfolios, CancellationToken cancellationToken);

        Task InvalidateAll(CancellationToken cancellationToken);
    }
}
