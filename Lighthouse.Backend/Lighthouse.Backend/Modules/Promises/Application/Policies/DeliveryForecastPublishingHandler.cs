using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.Promises.Application;

namespace Lighthouse.Backend.Modules.Promises.Application.Policies
{
    /// <summary>
    /// Broadcasts a Portfolio's forecasts to the sources its Deliveries follow, on the run that produced
    /// them.
    ///
    /// It hangs off the forecast rather than off the fetch because the numbers being published are the
    /// forecast's, and the two no longer happen in the same execution. The target dates it measures
    /// against are the freshest there are: the fetch pass re-syncs every bound Delivery from its source
    /// before it asks for this forecast at all.
    ///
    /// Best-effort, like the daily snapshot beside it. A Jira that would not take today's numbers must
    /// not cost the refresh that produced them, and the next forecast asks again.
    /// </summary>
    public class DeliveryForecastPublishingHandler(
        IUnitReader units,
        IConnectionReader connections,
        IDeliveryRepository deliveryRepository,
        IDeliveryForecastPublishingService publishingService,
        ILogger<DeliveryForecastPublishingHandler> logger) : IDomainEventHandler<PortfolioForecastsUpdated>
    {
        public async Task HandleAsync(PortfolioForecastsUpdated domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            try
            {
                var deliveries = deliveryRepository.GetRecordableByPortfolio(domainEvent.PortfolioId);

                // A Portfolio with no Delivery has nothing to publish, and publishing reads the histograms of
                // every forecast of its Features.
                if (deliveries.Count == 0)
                {
                    return;
                }

                var portfolio = units.FindPortfolio(domainEvent.PortfolioId);

                if (portfolio == null || connections.Find(portfolio.WorkTrackingSystemConnectionId) is not { } connection)
                {
                    return;
                }

                await publishingService.PublishForPortfolio(portfolio, connection, deliveries);

                // What publishing writes to a Delivery is what its source answered - that the Release is
                // not there, or the sentence it refused with. Somebody editing that Delivery while this
                // ran wins, exactly as they do on the refresh: this pass is holding a copy read before
                // that happened, and the next round asks the source again anyway.
                // Stryker disable all: the whole statement exists to put a line in front of an operator.
                // Which way its condition reads, and whether the line is written at all, are unobservable
                // to anything but a log reader - the save itself has already happened either way, and
                // that the round survives a refused save is asserted.
                if (!await deliveryRepository.TrySaveRecomputedDeliveries())
                {
                    logger.LogInformation(
                        "A Delivery of Portfolio {PortfolioId} was changed while its forecast was being published; what this round found out about its Release is picked up next time",
                        domainEvent.PortfolioId);
                }
                // Stryker restore all
            }
#pragma warning disable CA1031 // publishing is best-effort; a remote that would not take today's numbers must not cost the refresh that produced them
            catch (Exception exception)
#pragma warning restore CA1031
            {
                // Stryker disable all: what this branch does is let the round finish, and that is
                // asserted. Everything inside it is a sentence for an operator.
                logger.LogError(
                    exception,
                    "Could not publish the forecasts of Portfolio {PortfolioId} to the sources its Deliveries follow; the next forecast asks again",
                    domainEvent.PortfolioId);
                // Stryker restore all
            }
        }
    }
}
