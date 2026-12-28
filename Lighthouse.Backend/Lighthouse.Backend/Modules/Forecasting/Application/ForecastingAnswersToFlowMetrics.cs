using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// Answers the questions Flow metrics asks Forecasting, with the answers Forecasting already owns.
    /// </summary>
    /// <remarks>
    /// The how-many simulation is looked up on the first How-many question, not taken in the constructor, so that a unit's
    /// metrics can be built without building the simulation and everything it reads. The forecast window needs
    /// only the leaf capacity store, so that one is taken in the constructor.
    /// </remarks>
    public sealed class ForecastingAnswersToFlowMetrics(IServiceProvider serviceProvider, ILeafCapacityStore leafCapacityStore) : IHowManyForecaster, ITeamForecastWindow
    {
        private IHowManySimulation HowManySimulation => field ??= serviceProvider.GetRequiredService<IHowManySimulation>();

        public HowManyForecast HowMany(Throughput throughput, int days) => HowManySimulation.HowMany(throughput, days);

        public ThroughputSettings DaysOn(DateOnly day, Team team) => CapacityOf(team).ForecastWindowOn(day).Days;

        public int? RollingDaysOf(Team team) => CapacityOf(team).RollingThroughputHistoryDays;

        private LeafCapacityView CapacityOf(Team team) => leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id));
    }
}
