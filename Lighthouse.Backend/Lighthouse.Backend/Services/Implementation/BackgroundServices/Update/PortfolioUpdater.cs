using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using System.Diagnostics;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Services.Implementation.BackgroundServices.Update
{
    public class PortfolioUpdater(
        ILogger<PortfolioUpdater> logger,
        IServiceScopeFactory serviceScopeFactory,
        IUpdateQueueService updateQueueService,
        IOrphanedFeatureCleanupService cleanupService,
        IDomainEventDispatcher domainEventDispatcher,
        IForecastUpdater forecastUpdater,
        TimeProvider timeProvider)
        : UpdateServiceBase<Portfolio>(logger, serviceScopeFactory, updateQueueService, timeProvider, UpdateType.Features),
            IUnitRefreshSteps
    {
        public LevelRole Role => LevelRole.FeatureLevel;

        protected override RefreshSettings GetRefreshSettings()
        {
            using var scope = CreateServiceScope();
            return GetServiceFromServiceScope<IAppSettingService>(scope).GetFeatureRefreshSettings();
        }

        protected override bool ShouldUpdateEntity(Portfolio entity, RefreshSettings refreshSettings)
        {
            var minutesSinceLastUpdate = (CurrentInstant - entity.UpdateTime).TotalMinutes;

            // Stryker disable once all: what the tests pin about a skipped portfolio is that nothing naming it reaches an operator-visible log level. That is a claim about the level, not about this wording, so a mutant that rewrites the message kills nothing.
            Logger.LogDebug("Last Refresh of Work Items for Project {ProjectName} was {MinutesSinceLastUpdate} Minutes ago - Update should happen after {RefreshAfter} Minutes", entity.Name, minutesSinceLastUpdate, refreshSettings.RefreshAfter);

            return minutesSinceLastUpdate >= refreshSettings.RefreshAfter;
        }

        /// <summary>
        /// Somebody retiring or editing a Delivery while this refresh is already running wins. The
        /// refresh is holding copies read before that happened, so it is not reported as a failure
        /// when its write is refused: the next refresh reads the Deliveries again, and a Delivery
        /// that has been retired is by then not among the ones it is handed at all.
        /// </summary>
        private async Task SaveRecomputedDeliveries(IDeliveryRepository deliveryRepository, Portfolio project)
        {
            if (!await deliveryRepository.TrySaveRecomputedDeliveries())
            {
                Logger.LogInformation(
                    "A Delivery of Portfolio {PortfolioName} was changed while its refresh was running; the refresh leaves it as it now stands and will pick it up next time",
                    project.Name);
            }
        }

        protected override IReadOnlyList<Portfolio> StoredEntities(IServiceScope scope)
            => GetServiceFromServiceScope<IUnitReader>(scope).AllPortfolios();

        protected override async Task Update(int id, IServiceProvider serviceProvider)
        {
            var unitReader = serviceProvider.GetRequiredService<IUnitReader>();

            var licenseService = serviceProvider.GetRequiredService<ILicenseService>();
            var projectCount = unitReader.AllPortfolios().Count;

            var project = unitReader.FindPortfolio(id);
            if (project == null)
            {
                return;
            }

            var eligibility = UnitRefreshEligibility.For(
                new UnitView(UnitId.ForPortfolio(project.Id), project.Name, project.WorkTrackingSystemConnectionId),
                Role,
                licenseService.CanUsePremiumFeatures(),
                projectCount,
                project.NeedsItemTypes);

            if (eligibility is RefreshEligibility.Skip { Reason: SkipReason.FreeTierExceeded })
            {
                Logger.LogError("Skipped Refreshing project {TeamId} because the no Premium License was found and there are already {TeamCount} projects", project.Id, projectCount);
                return;
            }

            var connection = serviceProvider.GetRequiredService<IConnectionReader>().Find(project.WorkTrackingSystemConnectionId);
            if (connection == null)
            {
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
                try
                {
                    if (eligibility is RefreshEligibility.Skip)
                    {
                        outcome = KeptBecauseItNeedsItemTypes(project.Name);
                        itemCount = serviceProvider.GetRequiredService<IPortfolioRepository>().FeatureCountOf(project.Id);
                        success = true;
                        return;
                    }

                    var portfolioFeatureRefresh = serviceProvider.GetRequiredService<IPortfolioFeatureRefresh>();
                    var deliveryRepository = serviceProvider.GetRequiredService<IDeliveryRepository>();
                    var deliveryRuleService = serviceProvider.GetRequiredService<IDeliveryRuleService>();

                    outcome = await portfolioFeatureRefresh.UpdateFeaturesForPortfolio(new PortfolioOnItsConnection(project, connection));
                    await domainEventDispatcher.PublishAsync(new PortfolioFeaturesRefreshed(project.Id));

                    var deliverySourceSyncService = serviceProvider.GetRequiredService<IDeliverySourceSyncService>();

                    var deliveries = deliveryRepository.GetRecordableByPortfolio(project.Id);
                    deliveryRuleService.RecomputeRuleBasedDeliveries(project, connection, deliveries);

                    // Both passes decide what a Delivery holds, and both run before the one save, so a
                    // Delivery is written once per refresh however it was chosen. The source pass reads
                    // the Features the fetch above has just brought in, so it cannot move above it.
                    await deliverySourceSyncService.ResyncSourceBoundDeliveries(project, connection, deliveries);

                    await SaveRecomputedDeliveries(deliveryRepository, project);

                    // What this pass resolves and what the forecast below resolves belong to the same
                    // refresh round, and a round reaches the work tracking system once - at the end of
                    // whichever of its executions finishes last.
                    var writeBackTriggerService = serviceProvider.GetRequiredService<IWriteBackTriggerService>();
                    var writeBackCollector = serviceProvider.GetRequiredService<IWriteBackCollector>();

                    writeBackCollector.Stage(
                        connection,
                        writeBackTriggerService.ResolveFeatureWriteBackForPortfolio(project, connection, serviceProvider.GetRequiredService<IFeatureListReader>().FeaturesOfPortfolio(project.Id)));

                    // Forecasting here as well would run the unseeded simulation a second time for the
                    // same portfolio in one bulk refresh, and the operator would watch the delivery date
                    // settle and then move. Handing the intent to the forecast updater lets the queue
                    // collapse every request raised during this refresh into a single run.
                    forecastUpdater.TriggerUpdate(project.Id);

                    itemCount = serviceProvider.GetRequiredService<IPortfolioRepository>().FeatureCountOf(project.Id);
                    success = true;

                    WarnWhenTheUpdateLeavesTheLargePortfolio(project, new PortfolioSize(itemCount));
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
                            connection,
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
                        Type = RefreshType.Portfolio,
                        EntityId = project.Id,
                        EntityName = project.Name,
                        ItemCount = itemCount,
                        Mode = outcome.Mode,
                        RecordsScanned = outcome.RecordsScanned,
                        RecordsFetched = outcome.RecordsFetched,
                        DurationMs = stopwatch.ElapsedMilliseconds,
                        ExecutedAt = CurrentInstant,
                        Success = success,
                        Cancelled = cancelled,
                        RecordsPlacedFromLinksNamingMoreThanOneParent = outcome.RecordsPlacedFromLinksNamingMoreThanOneParent,
                        RecordsWhoseLinksNamedMoreThanOneParent = outcome.RecordsWhoseLinksNamedMoreThanOneParent,
                        Findings = success && outcome.Mode == SyncMode.Full ? [.. outcome.Findings] : null,
                    });

                    ReportUpdateSummary(serviceProvider, project.Name, outcome, stopwatch.ElapsedMilliseconds, success);

                    await RecordConnectionHealth(connection, success, cancelled);
                }
            }
            finally
            {
                await CleanUpOrphanedFeatures();
            }
        }

        private void WarnWhenTheUpdateLeavesTheLargePortfolio(Portfolio project, PortfolioSize size)
        {
            if (!size.IsOverThreshold)
            {
                return;
            }

            Logger.LogWarning(
                "Portfolio '{PortfolioName}' ({PortfolioId}) holds {FeatureCount} Features after its update, more than {Threshold}. Its pages and forecasts get slower; narrowing its query keeps them fast.",
                project.Name, project.Id, size.FeatureCount, PortfolioSize.Threshold);
        }

        private async Task CleanUpOrphanedFeatures()
        {
            try
            {
                await cleanupService.CleanupAsync();
            }
#pragma warning disable CA1031 // cleanup failures must not propagate to the refresh queue
            catch (Exception ex)
#pragma warning restore CA1031
            {
                Logger.LogWarning(ex, "Orphaned-feature cleanup after portfolio update failed (non-fatal)");
            }
        }
    }
}
