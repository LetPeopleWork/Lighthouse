using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Background
{
    /// <summary>The one refresh of a unit, which runs the steps of the unit's level, and the schedule that refreshes every unit whose data is due.</summary>
    public sealed class UnitUpdater(
        IEnumerable<IUnitRefreshSteps> levelSteps,
        IServiceScopeFactory serviceScopeFactory,
        TimeProvider timeProvider,
        ILogger<UnitUpdater> logger)
        : BackgroundService, IUnitRefresh
    {
        private static readonly LevelRole[] EveryLevel = [LevelRole.Leaf, LevelRole.FeatureLevel];

        private readonly IReadOnlyList<IUnitRefreshSteps> steps = [.. levelSteps];

        public void TriggerUpdate(UnitId unit) => StepsOf(unit.Role).TriggerUpdate(unit.Number);

        // Each level runs on the start delay and interval of its own refresh settings, so the timing of a unit's refresh does not change on upgrade.
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
            => Task.WhenAll(EveryLevel.Select(role => RefreshOnSchedule(role, stoppingToken)));

        private IUnitRefreshSteps StepsOf(LevelRole role)
            => steps.SingleOrDefault(candidate => candidate.Role == role)
                ?? throw new InvalidOperationException($"No refresh steps are registered for the {role} level, so its units cannot refresh. Register exactly one IUnitRefreshSteps whose Role is {role}.");

        private async Task RefreshOnSchedule(LevelRole role, CancellationToken stoppingToken)
        {
            logger.LogInformation("Start Executing Background Service for {LevelRole}", role);

            var settings = SettingsOf(role);
            var interval = settings.Interval;

            if (await WaitFor(TimeSpan.FromMinutes(settings.StartDelay), stoppingToken))
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    interval = RefreshDueUnits(role) ?? interval;
                    await WaitFor(TimeSpan.FromMinutes(interval), stoppingToken);
                }
            }

            logger.LogInformation("Stopping Executing Background Service for {LevelRole}", role);
        }

        // A failed round waits the level's interval too: retrying at once would never yield, and the other level's schedule shares this service.
        private async Task<bool> WaitFor(TimeSpan pause, CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(pause, timeProvider, stoppingToken);
                return true;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return false;
            }
        }

        // Returns the interval to wait before the next round, or null when the round failed and the last known interval stands.
        private int? RefreshDueUnits(LevelRole role)
        {
            try
            {
                logger.LogInformation("Starting Update for {LevelRole}", role);

                foreach (var unit in DueUnits(role))
                {
                    TriggerUpdate(unit);
                }

                var interval = SettingsOf(role).Interval;
                logger.LogInformation("Done Updating {LevelRole} - Waiting {Interval} Minutes till next execution", role, interval);
                return interval;
            }
#pragma warning disable CA1031 // one failed round must not end the schedule; the next round tries again
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "An exception occured: {Exception}.", exception);
                return null;
            }
        }

        // A due unit is not checked against the licence here: its level's steps ask that rule when they run, because only they may read the licence.
        private List<UnitId> DueUnits(LevelRole role)
        {
            using var scope = serviceScopeFactory.CreateScope();
            var services = scope.ServiceProvider;
            var settings = SettingsOf(role, services);
            var now = timeProvider.GetUtcNow().UtcDateTime;

            return [.. UnitsOf(role, services).Where(unit => IsDue(unit, settings, now)).Select(unit => IdOf(role, unit))];
        }

        private bool IsDue(WorkTrackingSystemOptionsOwner unit, RefreshSettings settings, DateTime now)
        {
            var minutesSinceLastUpdate = (now - unit.UpdateTime).TotalMinutes;

            logger.LogDebug("Last Refresh of {UnitName} was {MinutesSinceLastUpdate} Minutes ago - Update should happen after {RefreshAfter} Minutes", unit.Name, minutesSinceLastUpdate, settings.RefreshAfter);

            return minutesSinceLastUpdate >= settings.RefreshAfter;
        }

        private static UnitId IdOf(LevelRole role, WorkTrackingSystemOptionsOwner unit)
            => role == LevelRole.Leaf ? UnitId.ForTeam(unit.Id) : UnitId.ForPortfolio(unit.Id);

        private static List<WorkTrackingSystemOptionsOwner> UnitsOf(LevelRole role, IServiceProvider services)
            => role == LevelRole.Leaf
                ? [.. services.GetRequiredService<IRepository<Team>>().GetAll()]
                : [.. services.GetRequiredService<IRepository<Portfolio>>().GetAll()];

        private RefreshSettings SettingsOf(LevelRole role)
        {
            using var scope = serviceScopeFactory.CreateScope();
            return SettingsOf(role, scope.ServiceProvider);
        }

        private static RefreshSettings SettingsOf(LevelRole role, IServiceProvider services)
        {
            var appSettings = services.GetRequiredService<IAppSettingService>();
            return role == LevelRole.Leaf ? appSettings.GetTeamDataRefreshSettings() : appSettings.GetFeatureRefreshSettings();
        }
    }
}
