using System.Diagnostics;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Promises.Application.Policies
{
    public class DeliveryMetricSnapshotRecordingHandler(
        IDeliveryRepository deliveryRepository,
        DeliveryContentsReader contentsReader,
        IUnitReader unitReader,
        IDeliveryMetricSnapshotRepository snapshotRepository,
        DeliveryMetricValuesProjector projector,
        ILighthouseClock clock,
        ILogger<DeliveryMetricSnapshotRecordingHandler> logger) : IDomainEventHandler<PortfolioForecastsUpdated>
    {
        public async Task HandleAsync(PortfolioForecastsUpdated domainEvent, CancellationToken cancellationToken)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                // A refresh moves the dates of the Deliveries on the units above too, whose items are blended from these.
                Delivery[] deliveries = [.. deliveryRepository.GetRecordableByUpperUnit(domainEvent.PortfolioId), .. deliveryRepository.GetRecordableAboveUpperUnit(domainEvent.PortfolioId)];
                var contentsOfEach = await contentsReader.ContentsOf(deliveries);

                // Bug #5567: the recorded day, the forecast window start and the snapshot key are
                // all the same instance calendar day, read once.
                var today = clock.Today;
                var blackoutPeriods = projector.BlackoutPeriodsFor(contentsOfEach, today);

                var unitNames = unitReader.NamesOf(Feature.LeafUnitIdsOf(contentsOfEach.SelectMany(contents => contents.Features)));

                foreach (var contents in contentsOfEach)
                {
                    var values = projector.Project(contents, today, blackoutPeriods, unitNames);

                    var snapshot = snapshotRepository.GetOrCreateForDay(contents.Delivery.Id, today);
                    snapshot.TargetDateAtSnapshot = values.TargetDate;
                    snapshot.TotalWork = values.TotalWork;
                    snapshot.DoneWork = values.DoneWork;
                    snapshot.RemainingWork = values.RemainingWork;
                    snapshot.EstimatedItemCount = values.EstimatedItemCount;
                    snapshot.LikelihoodPercentage = values.LikelihoodPercentage;
                    snapshot.WhenDistributionJson = values.WhenDistributionJson;
                    snapshot.FeatureBreakdownJson = values.FeatureBreakdownJson;
                }

                await snapshotRepository.Save();

                stopwatch.Stop();
                logger.LogDebug(
                    "Recorded delivery metric snapshots for upper unit {UpperUnitId}: {SnapshotCount} deliveries in {ElapsedMilliseconds}ms",
                    domainEvent.PortfolioId, deliveries.Length, stopwatch.ElapsedMilliseconds);
            }
            catch (Exception exception)
            {
                stopwatch.Stop();
                logger.LogError(
                    exception,
                    "Failed to record delivery metric snapshots for upper unit {UpperUnitId} after {ElapsedMilliseconds}ms; snapshot recording is best-effort and the next forecast update will retry",
                    domainEvent.PortfolioId, stopwatch.ElapsedMilliseconds);
            }
        }
    }
}
