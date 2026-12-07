using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using System.Diagnostics;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Background
{
    public class ForecastUpdater(
        ILogger<ForecastUpdater> logger,
        IServiceScopeFactory serviceScopeFactory,
        IUpdateQueueService updateQueueService,
        IDomainEventDispatcher domainEventDispatcher,
        IUpdateStatusStore updateStatusStore,
        UpdateCancellationContext cancellationContext,
        TimeProvider timeProvider)
        : UpdateServiceBase<Portfolio>(logger, serviceScopeFactory, updateQueueService, timeProvider, UpdateType.Forecasts),
            IForecastUpdater
    {
        private readonly IServiceScopeFactory scopeFactory = serviceScopeFactory;
        private readonly IUpdateQueueService queueService = updateQueueService;

        /// <summary>
        /// During a bulk refresh every team that finishes asks for a forecast, and the first one to finish
        /// would produce a date that the teams finishing after it immediately invalidate - the operator sees
        /// a delivery date settle and then move. Waiting until no team of this portfolio is still queued
        /// leaves the last team to finish as the one that forecasts. A team that is already running is not
        /// waited for: a team announces its refresh while its own work is still marked running, so counting
        /// that would make every request wait on the very refresh that asked for it and nothing would ever
        /// be forecast. The wait is a hand-over rather than a skip: the forecast a team asked for is the one
        /// its write is owed, so dropping it would lose that write until the next periodic refresh, and the
        /// last team of a bulk refresh may well be one that failed and therefore never asks at all.
        /// </summary>
        public override void TriggerUpdate(int id)
        {
            if (AForecastForThisPortfolioIsAlreadyOwed(id))
            {
                return;
            }

            var teamsStillWaiting = TeamsOfThePortfolioWaitingToRefresh(id);

            if (teamsStillWaiting.Count > 0)
            {
                HoldTheForecastUntil(id, teamsStillWaiting);
                return;
            }

            base.TriggerUpdate(id);
        }

        /// <summary>
        /// Forecasts now, for a person who asked for one and is watching for the answer. The waiting above
        /// is there for a bulk refresh nobody asked for; someone who pressed a button and was told it
        /// worked has to see it happen, so this run goes ahead whatever else is in flight. A forecast that
        /// was already waiting is left exactly where it is: it runs once the teams it waits for have
        /// landed, over data this run could not have seen. The run that goes ahead is the one queued here,
        /// so a request that was queued earlier still waits as it would have, and this one never does.
        /// </summary>
        public void TriggerImmediateUpdate(int id)
        {
            Enqueue(id, serviceProvider => Forecast(id, serviceProvider));
        }

        /// <summary>
        /// The forecast a waiting request owes, now that the teams it waited for have left the queue.
        /// Unlike a fresh request it never stands down: a forecast someone asked for by hand can have
        /// joined the queue in the meantime, and standing down here would leave the refresh round this
        /// request keeps a place in waiting for a run that never comes - so the write that round collected
        /// would never reach the work tracking system. Anything still queued that this run would collide
        /// with is waited for instead, which passes the place on rather than giving it up.
        /// </summary>
        private void RunTheWaitingForecast(int portfolioId)
        {
            var stillToClear = WorkTheWaitingForecastWouldCollideWith(portfolioId);

            if (stillToClear.Count > 0)
            {
                HoldTheForecastUntil(portfolioId, stillToClear);
                return;
            }

            base.TriggerUpdate(portfolioId);
        }

        private void HoldTheForecastUntil(int portfolioId, IReadOnlyCollection<UpdateKey> waitingOn)
        {
            queueService.HoldUntilQueuedWorkClears(
                ForecastKeyFor(portfolioId), waitingOn, () => RunTheWaitingForecast(portfolioId));
        }

        private List<UpdateKey> WorkTheWaitingForecastWouldCollideWith(int portfolioId)
        {
            var forecastKey = ForecastKeyFor(portfolioId);
            var stillToClear = TeamsOfThePortfolioWaitingToRefresh(portfolioId);

            if (updateStatusStore.HasQueuedWork([forecastKey]))
            {
                stillToClear.Add(forecastKey);
            }

            return stillToClear;
        }

        /// <summary>
        /// A forecast that is parked, or sitting in the queue and not started, has not read anything yet, so
        /// it will see whatever the caller just wrote. Asking for a second one would only run the unseeded
        /// simulation again and move a date the first one is about to show. A forecast that is already
        /// running deliberately does not count: it read its data before this request existed, so that
        /// request still needs a run of its own.
        /// </summary>
        private bool AForecastForThisPortfolioIsAlreadyOwed(int portfolioId)
        {
            var forecastKey = ForecastKeyFor(portfolioId);

            return queueService.IsHeld(forecastKey) || updateStatusStore.HasQueuedWork([forecastKey]);
        }

        private List<UpdateKey> TeamsOfThePortfolioWaitingToRefresh(int portfolioId)
        {
            using var scope = scopeFactory.CreateScope();
            var teamKeys = scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().TeamIdsOf(portfolioId)
                .Select(teamId => new UpdateKey(UpdateType.Team, teamId))
                .ToList();

            return updateStatusStore.HasQueuedWork(teamKeys) ? teamKeys : [];
        }

        private static UpdateKey ForecastKeyFor(int portfolioId)
        {
            return new UpdateKey(UpdateType.Forecasts, portfolioId);
        }

        /// <summary>
        /// In a bulk refresh the forecast a team hands over can reach the queue before the refresh of its own
        /// Portfolio does. That refresh asks for a forecast once it has read the Features, so forecasting now
        /// would draw a date the refresh replaces moments later and announce the Portfolio twice. The run waits
        /// for the refresh instead, the same hand-over as waiting for a team: if the refresh fails and never
        /// asks, the forecast still runs once it has left the queue. A forecast asked for by hand never comes here.
        /// </summary>
        private bool WaitsForThePortfoliosOwnRefresh(int portfolioId)
        {
            var portfolioRefresh = new UpdateKey(UpdateType.Features, portfolioId);

            if (!updateStatusStore.HasQueuedWork([portfolioRefresh]))
            {
                return false;
            }

            HoldTheForecastUntil(portfolioId, [portfolioRefresh]);
            return true;
        }

        protected override RefreshSettings GetRefreshSettings()
        {
            throw new NotSupportedException("Forecast Update Service does not support periodic refresh");
        }

        protected override bool ShouldUpdateEntity(Portfolio entity, RefreshSettings refreshSettings)
        {
            throw new NotSupportedException("Forecast Update Service does not support periodic refresh");
        }

        protected override IReadOnlyList<Portfolio> StoredEntities(IServiceScope scope)
            => GetServiceFromServiceScope<IUnitReader>(scope).AllPortfolios();

        protected override async Task Update(int id, IServiceProvider serviceProvider)
        {
            if (WaitsForThePortfoliosOwnRefresh(id))
            {
                return;
            }

            await Forecast(id, serviceProvider);
        }

        /// <summary>
        /// The round moves onto the forecast threads once, here, and stays there: everything it starts and every
        /// await inside it follows the scheduler it runs on, so a long round never holds the threads that answer pages.
        /// It also stops when Lighthouse stops, before anything is saved: the shutdown waits for the update under way,
        /// and a round left to finish would replace every forecast with one drawn while the process was going away.
        /// </summary>
        private async Task Forecast(int id, IServiceProvider serviceProvider)
        {
            var lane = serviceProvider.GetRequiredService<ForecastLane>();
            var operatorStop = cancellationContext.Current;
            var lighthouseStopping = serviceProvider.GetService<IHostApplicationLifetime>()?.ApplicationStopping ?? CancellationToken.None;

            using var stopsWhenAskedOrWithLighthouse = CancellationTokenSource.CreateLinkedTokenSource(operatorStop, lighthouseStopping);
            cancellationContext.Current = stopsWhenAskedOrWithLighthouse.Token;

            try
            {
                await Task.Factory.StartNew(
                    () => ForecastOnTheLane(id, serviceProvider),
                    CancellationToken.None,
                    TaskCreationOptions.DenyChildAttach,
                    lane.Scheduler).Unwrap();
            }
            catch (OperationCanceledException stopped) when (lighthouseStopping.IsCancellationRequested && !operatorStop.IsCancellationRequested)
            {
                Logger.LogInformation(stopped, "The forecast of portfolio {PortfolioId} was stopped because Lighthouse is stopping; every Feature keeps the forecast it had.", id);
            }
        }

        private async Task ForecastOnTheLane(int id, IServiceProvider serviceProvider)
        {
            var portfolio = serviceProvider.GetRequiredService<IPortfolioRepository>().OneWithoutForecasts(id);

            if (portfolio == null)
            {
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var success = false;
            var cancelled = false;
            var skipped = false;
            var itemCount = 0;
            ForecastRunOutcome? outcome = null;

            try
            {
                outcome = await ForecastPortfolio(portfolio, serviceProvider);
                var confirmWatch = Stopwatch.StartNew();
                await ConfirmTheForecastsAreCurrent(outcome, serviceProvider);
                await PassTheForecastOn(portfolio, outcome, confirmWatch.ElapsedMilliseconds, serviceProvider);
                await RecordWhatTheForecastWasComputedFrom(portfolio.Id, outcome, serviceProvider);

                itemCount = serviceProvider.GetRequiredService<IPortfolioRepository>().FeatureCountOf(portfolio.Id);
                skipped = WasSkipped(outcome);
                success = true;
            }
            catch (OperationCanceledException) when (cancellationContext.Current.IsCancellationRequested)
            {
                cancelled = true;
                throw;
            }
            finally
            {
                stopwatch.Stop();

                if (!success && outcome is not ForecastRunOutcome.Computed)
                {
                    await ForgetWhatTheForecastWasComputedFrom(portfolio.Id);
                }

                await domainEventDispatcher.PublishAsync(
                    ForecastRoundFinished.For(portfolio, itemCount, stopwatch.ElapsedMilliseconds, CurrentInstant, success, cancelled, skipped),
                    CancellationToken.None);
                ReportForecastSummary(serviceProvider, portfolio.Name, stopwatch.ElapsedMilliseconds, success, cancelled, skipped);
            }
        }

        private Task<ForecastRunOutcome> ForecastPortfolio(Portfolio portfolio, IServiceProvider serviceProvider)
        {
            var instanceDay = serviceProvider.GetRequiredService<ILighthouseClock>().Today;

            return serviceProvider.GetRequiredService<IForecastService>().UpdateForecastsForPortfolio(portfolio, instanceDay, cancellationContext.Current);
        }

        /// <summary>
        /// A skipped run still stages its write-back and announces itself, because what listens for the
        /// announcement (the day's snapshot, the write-back of forecast dates) does not care whether the
        /// numbers were drawn again, only that they are current.
        /// </summary>
        /// <param name="confirmMs">How long confirming unchanged forecasts took; it is the only write of a quiet round, so it counts as its save.</param>
        private async Task PassTheForecastOn(Portfolio portfolio, ForecastRunOutcome outcome, long confirmMs, IServiceProvider serviceProvider)
        {
            var publishWatch = Stopwatch.StartNew();
            await StageTheWriteBackAndAnnounce(portfolio, serviceProvider);
            var publishMs = publishWatch.ElapsedMilliseconds;

            Logger.LogDebug("Forecast round timings | Portfolio '{Portfolio}' | gather={GatherMs}ms | simulate={SimulateMs}ms | save={SaveMs}ms | publish={PublishMs}ms",
                portfolio.Name, outcome.GatherMs, outcome.SimulateMs, outcome.SaveMs + confirmMs, publishMs);
        }

        private static bool WasSkipped(ForecastRunOutcome outcome) => outcome is ForecastRunOutcome.ConfirmedUnchanged;

        private async Task StageTheWriteBackAndAnnounce(Portfolio portfolio, IServiceProvider serviceProvider)
        {
            var (connection, updates) = await ResolveTheForecastWriteBack(portfolio, serviceProvider);
            serviceProvider.GetRequiredService<IWriteBackCollector>().Stage(connection, updates);

            await domainEventDispatcher.PublishAsync(new PortfolioForecastsUpdated(portfolio.Id));
        }

        /// <summary>
        /// The forecasts are already saved by the time the write-back is resolved, so a write-back that cannot
        /// be read stages nothing rather than failing a round whose forecasts are current: the announcement
        /// still goes out and the inputs are still recorded. A stop is not such a failure and still stops the round.
        /// </summary>
        private async Task<(WorkTrackingSystemConnection Connection, IReadOnlyList<WriteBackFieldUpdate> Updates)> ResolveTheForecastWriteBack(Portfolio portfolio, IServiceProvider serviceProvider)
        {
            try
            {
                return await ReadAndResolveTheForecastWriteBack(portfolio, serviceProvider);
            }
#pragma warning disable CA1031
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                Logger.LogError(exception, "Forecast write-back could not be resolved for Portfolio {PortfolioId} ({PortfolioName}): {ErrorMessage}",
                    portfolio.Id, portfolio.Name, exception.Message);
                return (portfolio.WorkTrackingSystemConnection, []);
            }
        }

        /// <summary>
        /// Staging dates needs the forecasts as they are stored now, histograms and all, so the write-back asks the forecast port for them here, after
        /// the round saved, and only for a Portfolio whose connection maps a forecast to a field the licence lets
        /// us write. The mappings are read from the connection itself: the Portfolio this round carries is read
        /// without them, and without forecasts, so resolving against it would stage nothing. The updates come back
        /// with that same connection, so a round never replaces a connection that carries its mappings with one that does not.
        /// </summary>
        private static async Task<(WorkTrackingSystemConnection Connection, IReadOnlyList<WriteBackFieldUpdate> Updates)> ReadAndResolveTheForecastWriteBack(Portfolio portfolio, IServiceProvider serviceProvider)
        {
            var connection = serviceProvider.GetRequiredService<IConnectionReader>().Find(portfolio.WorkTrackingSystemConnection.Id);

            if (connection is null || !MapsAForecast(connection) || !serviceProvider.GetRequiredService<ILicenseService>().CanUsePremiumFeatures())
            {
                return (portfolio.WorkTrackingSystemConnection, []);
            }

            var withItsFeatures = new Portfolio { Id = portfolio.Id, Name = portfolio.Name, WorkTrackingSystemConnection = connection };

            return (connection, await serviceProvider.GetRequiredService<IWriteBackTriggerService>().ResolveForecastWriteBackForPortfolio(withItsFeatures, serviceProvider.GetRequiredService<IFeatureListReader>().FeaturesOfPortfolio(portfolio.Id)));
        }

        private static bool MapsAForecast(WorkTrackingSystemConnection connection)
            => connection.WriteBackMappingDefinitions.Exists(mapping =>
                mapping.AppliesTo == WriteBackAppliesTo.Portfolio
                && (WriteBackValueSources.Completion.Contains(mapping.ValueSource) || WriteBackValueSources.Start.Contains(mapping.ValueSource)));

        /// <summary>
        /// A skipped forecast was not drawn again, but it was checked against current data, so every Feature
        /// it covers reads as last updated now rather than at the run that computed it. The time is taken the
        /// same way a computed forecast takes its own.
        /// </summary>
        private async Task ConfirmTheForecastsAreCurrent(ForecastRunOutcome outcome, IServiceProvider serviceProvider)
        {
            if (outcome is not ForecastRunOutcome.ConfirmedUnchanged confirmed)
            {
                return;
            }

            await serviceProvider.GetRequiredService<IItemForecastStore>()
                .ConfirmForecastsAsOf(confirmed.FeatureIds, CurrentInstant, cancellationContext.Current);
        }

        /// <summary>
        /// Recorded last, once everything the run owes is staged and announced: a recorded value is the
        /// promise that the stored forecasts are current, and a later quiet round trusts it without looking.
        /// The inputs replace only the mark the run put down before saving, so a run that fails anywhere in
        /// between, or a press or a restart that changed the value meanwhile, leaves the next round to compute.
        /// A run that could not fingerprint its inputs leaves its mark, which computes next time too.
        /// </summary>
        private async Task RecordWhatTheForecastWasComputedFrom(int portfolioId, ForecastRunOutcome outcome, IServiceProvider serviceProvider)
        {
            if (outcome is not ForecastRunOutcome.Computed { FreshFingerprint: { } fresh } computed)
            {
                return;
            }

            var recorded = computed.RunMark is { } runMark
                && await serviceProvider.GetRequiredService<IForecastInputFingerprintStore>()
                    .TrySet(UnitId.ForPortfolio(portfolioId), runMark, fresh, cancellationContext.Current);

            if (!recorded)
            {
                Logger.LogDebug("Forecast inputs of Portfolio {Id} not recorded: a press or a restart landed during the run", portfolioId);
            }
        }

        /// <summary>
        /// A run that failed or was stopped before the forecast answered, or part way through confirming an
        /// unchanged one, can leave what was recorded before it standing, and the next round must not trust it.
        /// A run that answered with a computed forecast needs none of this: the mark it put down before saving
        /// already stands in place of the inputs. Forgetting is best effort and must not turn a failed forecast
        /// into a different failure, so it runs in a scope of its own and is never cancelled.
        /// </summary>
        private async Task ForgetWhatTheForecastWasComputedFrom(int portfolioId)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>()
                    .Invalidate([UnitId.ForPortfolio(portfolioId)], CancellationToken.None);
            }
            // The forecast already failed; failing to forget its inputs must not replace that failure.
#pragma warning disable CA1031
            catch (Exception exception)
#pragma warning restore CA1031
            {
                Logger.LogWarning(exception, "Could not forget the forecast inputs of Portfolio {Id}: {Exception}", portfolioId, exception.Message);
            }
        }
    }
}
