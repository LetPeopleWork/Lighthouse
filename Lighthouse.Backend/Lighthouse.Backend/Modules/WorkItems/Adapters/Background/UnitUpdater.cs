using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Background
{
    /// <summary>
    /// The one refresh of a unit, which runs the steps of the unit's level, and the loop that requests every unit
    /// whose data would otherwise get older than its level's freshness value before the next check.
    /// </summary>
    public sealed class UnitUpdater(
        IEnumerable<IUnitRefreshSteps> levelSteps,
        IServiceScopeFactory serviceScopeFactory,
        RefreshLoopWakeUp wakeUp,
        TimeProvider timeProvider,
        ILogger<UnitUpdater> logger,
        IConfiguration? configuration = null)
        : BackgroundService, IUnitRefresh
    {
        public const string StartDelayKey = "PeriodicRefresh:StartDelayMinutes";

        private const int DefaultStartDelayMinutes = 10;

        // A failed check cannot read the check period, and retrying at once would never yield.
        private static readonly TimeSpan AfterAFailedCheck = TimeSpan.FromMinutes(5);

        private static readonly Task NeverWakes = new TaskCompletionSource().Task;

        private readonly IReadOnlyList<IUnitRefreshSteps> steps = [.. levelSteps];

        public void TriggerUpdate(UnitId unit) => StepsOf(unit.Role).TriggerUpdate(unit.Number);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Start Executing the refresh loop");

            // The trackers are not asked while the server is still starting.
            var keepRunning = await Sleep(TimeSpan.FromMinutes(StartDelayMinutes()), NeverWakes, stoppingToken);
            while (keepRunning)
            {
                var wokenBy = wakeUp.Next;
                var pause = await CheckEveryUnit(stoppingToken);
                keepRunning = await Sleep(pause, wokenBy, stoppingToken);
            }

            logger.LogInformation("Stopping the refresh loop");
        }

        private int StartDelayMinutes() => Math.Max(0, configuration?.GetValue(StartDelayKey, DefaultStartDelayMinutes) ?? DefaultStartDelayMinutes);

        private IUnitRefreshSteps StepsOf(LevelRole role)
            => steps.SingleOrDefault(candidate => candidate.Role == role)
                ?? throw new InvalidOperationException($"No refresh steps are registered for the {role} level, so its units cannot refresh. Register exactly one IUnitRefreshSteps whose Role is {role}.");

        private async Task<bool> Sleep(TimeSpan pause, Task wokenBy, CancellationToken stoppingToken)
        {
            using var sleep = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            await Task.WhenAny(Task.Delay(pause, timeProvider, sleep.Token), wokenBy);
            await sleep.CancelAsync();
            return !stoppingToken.IsCancellationRequested;
        }

        // Returns how long to sleep before the next check.
        private async Task<TimeSpan> CheckEveryUnit(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = serviceScopeFactory.CreateScope();
                var services = scope.ServiceProvider;
                var freshness = services.GetRequiredService<IDataFreshnessPolicy>();
                var now = timeProvider.GetUtcNow().UtcDateTime;

                // A due unit is not checked against the licence here: its level's steps ask that rule when they run, because only they may read the licence.
                foreach (var (unit, lastRefresh) in UnitsOf(services))
                {
                    var ageMinutes = (int)Math.Floor((now - lastRefresh).TotalMinutes);
                    if (await freshness.IsDue(unit, ageMinutes, stoppingToken))
                    {
                        logger.LogDebug("The data of {Unit} is {Age} minutes old - requesting its refresh", unit, ageMinutes);
                        TriggerUpdate(unit);
                    }
                }

                var pause = await freshness.UntilTheNextCheck(stoppingToken);
                logger.LogInformation("Checked every unit - next check in {Pause}", pause);
                return pause;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return AfterAFailedCheck;
            }
#pragma warning disable CA1031 // one failed check must not end the loop; the next check tries again
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "An exception occured: {Exception}.", exception);
                return AfterAFailedCheck;
            }
        }

        private static List<(UnitId Unit, DateTime LastRefresh)> UnitsOf(IServiceProvider services)
            => services.GetRequiredService<IRepository<Team>>().GetAll().Select(team => (UnitId.ForTeam(team.Id), team.UpdateTime))
                .Concat(services.GetRequiredService<IRepository<Portfolio>>().GetAll().Select(portfolio => (UnitId.ForPortfolio(portfolio.Id), portfolio.UpdateTime)))
                .ToList();
    }
}
