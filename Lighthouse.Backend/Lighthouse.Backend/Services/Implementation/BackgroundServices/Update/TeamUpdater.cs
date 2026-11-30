using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using System.Diagnostics;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Services.Implementation.BackgroundServices.Update
{
    public class TeamUpdater(
        ILogger<TeamUpdater> logger,
        IServiceScopeFactory serviceScopeFactory,
        IUpdateQueueService updateQueueService,
        TimeProvider timeProvider)
        : UpdateServiceBase<Team>(logger, serviceScopeFactory, updateQueueService, timeProvider, UpdateType.Team), ITeamUpdater, IUnitRefreshSteps
    {
        public LevelRole Role => LevelRole.Leaf;

        protected override RefreshSettings GetRefreshSettings()
        {
            using var scope = CreateServiceScope();
            return GetServiceFromServiceScope<IAppSettingService>(scope).GetTeamDataRefreshSettings();
        }

        protected override async Task Update(int id, IServiceProvider serviceProvider)
        {
            var teamRepository = serviceProvider.GetRequiredService<IRepository<Team>>();

            var licenseService = serviceProvider.GetRequiredService<ILicenseService>();
            var teamCount = teamRepository.GetAll().Count();

            var team = teamRepository.GetById(id);
            if (team == null)
            {
                return;
            }

            var eligibility = UnitRefreshEligibility.For(
                new UnitView(UnitId.ForTeam(team.Id), team.Name, team.WorkTrackingSystemConnectionId),
                Role,
                licenseService.CanUsePremiumFeatures(),
                teamCount,
                team.NeedsItemTypes);

            if (eligibility is RefreshEligibility.Skip skipped)
            {
                LogSkipped(skipped.Reason, team, teamCount);
                return;
            }

            var refreshLogService = serviceProvider.GetRequiredService<IRefreshLogService>();
            var stopwatch = Stopwatch.StartNew();
            var success = false;
            var cancelled = false;
            var itemCount = 0;
            var outcome = SyncOutcome.None;

            try
            {
                var teamDataService = serviceProvider.GetRequiredService<ITeamDataService>();
                outcome = await teamDataService.UpdateTeamData(team);

                var writeBackTriggerService = serviceProvider.GetRequiredService<IWriteBackTriggerService>();
                serviceProvider.GetRequiredService<IWriteBackCollector>().Stage(
                    team.WorkTrackingSystemConnection,
                    writeBackTriggerService.ResolveWriteBackForTeam(team));

                itemCount = team.WorkItems.Count;
                success = true;
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
                throw;
            }
            catch (UnreadableSecretException exception)
            {
                outcome = outcome with
                {
                    Reason = BuildUnreadableSecretReason(
                        exception,
                        team.WorkTrackingSystemConnection,
                        serviceProvider.GetRequiredService<ICryptoService>()),
                };

                throw;
            }
            catch (WorkTrackingRefusedException refusal)
            {
                outcome = outcome with { Reason = BuildRefusalReason(refusal) };

                throw;
            }
            catch (WorkTrackingReadException failure)
            {
                outcome = outcome with { Reason = BuildReadFailureReason(failure) };

                throw;
            }
            finally
            {
                stopwatch.Stop();
                await refreshLogService.LogRefreshAsync(new RefreshLog
                {
                    Type = RefreshType.Team,
                    EntityId = team.Id,
                    EntityName = team.Name,
                    ItemCount = itemCount,
                    Mode = outcome.Mode,
                    RecordsScanned = outcome.RecordsScanned,
                    RecordsFetched = outcome.RecordsFetched,
                    DurationMs = stopwatch.ElapsedMilliseconds,
                    ExecutedAt = CurrentInstant,
                    Success = success,
                    Cancelled = cancelled,
                    RecordsWhoseLinksNamedMoreThanOneParent = outcome.RecordsWhoseLinksNamedMoreThanOneParent,
                    RecordsPlacedFromLinksNamingMoreThanOneParent = outcome.RecordsPlacedFromLinksNamingMoreThanOneParent,
                    Findings = success && outcome.Mode == SyncMode.Full ? [.. outcome.Findings] : null,
                });

                ReportUpdateSummary(serviceProvider, team.Name, outcome, stopwatch.ElapsedMilliseconds, success);

                await RecordConnectionHealth(team.WorkTrackingSystemConnection, success, cancelled);
            }
        }

        private void LogSkipped(SkipReason reason, Team team, int teamCount)
        {
            if (reason == SkipReason.FreeTierExceeded)
            {
                Logger.LogError("Skipped Refreshing team {TeamId} because the no Premium License was found and there are already {TeamCount} teams", team.Id, teamCount);
                return;
            }

            Logger.LogInformation("Not refreshing {UnitName}: it reads no item types, so its data is kept until one is ticked", team.Name);
        }

        protected override bool ShouldUpdateEntity(Team entity, RefreshSettings refreshSettings)
        {
            var minutesSinceLastUpdate = (CurrentInstant - entity.UpdateTime).TotalMinutes;

            // Stryker disable once all: what the tests pin about a skipped team is that nothing at Information level names it. That is a claim about the level, not about this wording, so a mutant that rewrites the message kills nothing.
            Logger.LogDebug("Last Refresh of team {TeamName} was {MinutesSinceLastUpdate} Minutes ago - Update should happen after {RefreshAfter} Minutes", entity.Name, minutesSinceLastUpdate, refreshSettings.RefreshAfter);

            return minutesSinceLastUpdate >= refreshSettings.RefreshAfter;
        }
    }
}
