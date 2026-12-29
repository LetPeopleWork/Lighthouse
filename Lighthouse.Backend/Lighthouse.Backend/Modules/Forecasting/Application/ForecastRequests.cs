using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// A person's request for new forecasts. An upper unit has its own forecast, a leaf unit asks for the one of every
    /// unit it works for.
    /// </summary>
    public class ForecastRequests(
        IUnitReader unitReader,
        IFeatureWorkReader featureWork,
        IForecastInputFingerprintStore fingerprintStore,
        IForecastUpdater forecastUpdater)
    {
        /// <summary>How many forecasts were asked for, or null when there is no such unit.</summary>
        public async Task<int?> Ask(UnitId unit, CancellationToken cancellationToken)
        {
            if (!unitReader.Exists(unit))
            {
                return null;
            }

            IReadOnlyCollection<int> numbers = unit.IsUpper ? [unit.Number] : featureWork.GetPortfolioIdsForTeam(unit.Number);

            // Forgotten before anything is queued: a run that starts at once would otherwise skip on what it remembers.
            await fingerprintStore.Invalidate([.. numbers.Select(unitReader.FindUpperUnit).OfType<Portfolio>().Select(UnitId.Of)], cancellationToken);

            foreach (var number in numbers)
            {
                forecastUpdater.TriggerImmediateUpdate(number);
            }

            return numbers.Count;
        }
    }
}
