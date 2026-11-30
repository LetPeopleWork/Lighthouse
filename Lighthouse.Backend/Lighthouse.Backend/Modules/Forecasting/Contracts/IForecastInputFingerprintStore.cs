using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// Holds what each Portfolio's last forecast was computed from, so a refresh with unchanged inputs can skip the
    /// forecast. Every write is a compare-and-set against the value the forecast read when it gathered its inputs.
    /// </summary>
    public interface IForecastInputFingerprintStore
    {
        /// <summary>What the Portfolio's last forecast was computed from, a mark of a run, an invalidation, or nothing.</summary>
        Task<string?> Read(UnitId portfolio, CancellationToken cancellationToken);

        /// <summary>
        /// Records the inputs a forecast was computed from, but only if nobody changed the stored value since
        /// that forecast read it. Answers whether the value was recorded: a person who asked for a fresh
        /// forecast while this one ran has invalidated it, and that request has to win.
        /// </summary>
        Task<bool> TrySet(UnitId portfolio, string? readAtGather, string fresh, CancellationToken cancellationToken);

        /// <summary>
        /// Replaces the stored inputs with a mark of this run, new on every call and never equal to any inputs,
        /// but only if nobody changed the stored value since the run read it. Taken just before a computed
        /// forecast is saved, so a run that fails or dies after saving leaves the next one to compute. Answers
        /// the mark, or null when the value had already changed.
        /// </summary>
        Task<string?> TryMarkRunning(UnitId portfolio, string? readAtGather, CancellationToken cancellationToken);

        /// <summary>
        /// Replaces the recorded inputs of each of these Portfolios with a value no forecast ever computed from,
        /// new on every call, so the next forecast of each one computes in full.
        /// </summary>
        Task Invalidate(IReadOnlyCollection<UnitId> portfolios, CancellationToken cancellationToken);

        /// <summary>
        /// Invalidates the recorded inputs of every Portfolio. Run when the app starts, because another build may
        /// have computed forecasts in between without recording what it computed them from.
        /// </summary>
        Task InvalidateAll(CancellationToken cancellationToken);
    }
}
