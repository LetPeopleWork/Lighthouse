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
    /// The forecast service is looked up on the first How-many question, not taken in the constructor: the forecast
    /// service needs the team metrics service, which needs this answer, so taking it eagerly would make building
    /// either of them recurse until the process runs out of stack. The forecast window needs no such care: the leaf
    /// capacity store depends on nothing in Flow metrics, so it is taken in the constructor.
    /// </remarks>
    public sealed class ForecastingAnswersToFlowMetrics(IServiceProvider serviceProvider, ILeafCapacityStore leafCapacityStore) : IHowManyForecaster, ITeamForecastWindow
    {
        private IForecastService ForecastService => field ??= serviceProvider.GetRequiredService<IForecastService>();

        public HowManyForecast HowMany(Throughput throughput, int days) => ForecastService.HowMany(throughput, days);

        public ThroughputSettings DaysOn(DateOnly day, Team team) => CapacityOf(team).ForecastWindowOn(day).Days;

        public int? RollingDaysOf(Team team) => CapacityOf(team).RollingThroughputHistoryDays;

        private LeafCapacityView CapacityOf(Team team) => leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id));
    }
}
