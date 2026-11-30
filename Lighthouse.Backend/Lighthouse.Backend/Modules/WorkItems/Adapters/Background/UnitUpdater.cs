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

        // Each level keeps the start delay and the interval of its own refresh settings, as the two schedules did.
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
            => Task.WhenAll(EveryLevel.Select(role => RefreshOnSchedule(role, stoppingToken)));

        private IUnitRefreshSteps StepsOf(LevelRole role)
            => steps.SingleOrDefault(candidate => candidate.Role == role)
                ?? throw new InvalidOperationException($"No refresh steps are registered for the {role} level, so its units cannot refresh. Register exactly one IUnitRefreshSteps whose Role is {role}.");

        private async Task RefreshOnSchedule(LevelRole role, CancellationToken stoppingToken)
        {
            logger.LogInformation("Start Executing Background Service for {LevelRole}", role);

            await Task.Delay(TimeSpan.FromMinutes(SettingsOf(role).StartDelay), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                await RefreshDueUnits(role, stoppingToken);
            }

            logger.LogInformation("Stopping Executing Background Service for {LevelRole}", role);
        }

        private async Task RefreshDueUnits(LevelRole role, CancellationToken stoppingToken)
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
                await Task.Delay(TimeSpan.FromMinutes(interval), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // The host is stopping; the loop ends on its next check.
            }
#pragma warning disable CA1031 // one failed round must not end the schedule; the next round tries again
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "An exception occured: {Exception}.", exception);
            }
        }

        // Whether a due unit may refresh is asked by its level's steps, with the licence the loop may not read.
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

        // Until one freshness value replaces them, each level reads the refresh settings it had.
        private static RefreshSettings SettingsOf(LevelRole role, IServiceProvider services)
        {
            var appSettings = services.GetRequiredService<IAppSettingService>();
            return role == LevelRole.Leaf ? appSettings.GetTeamDataRefreshSettings() : appSettings.GetFeatureRefreshSettings();
        }
    }
}
