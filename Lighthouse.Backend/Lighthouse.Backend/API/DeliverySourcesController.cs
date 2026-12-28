using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/portfolios/{portfolioId:int}/delivery-sources")]
    [Route("api/latest/portfolios/{portfolioId:int}/delivery-sources")]
    [ApiController]
    public class DeliverySourcesController(
        IUnitReader units,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        IDeliverySourceResolver deliverySourceResolver,
        IBlackoutPeriodService blackoutPeriodService,
        IBlockedItemService blockedItemService,
        ILighthouseClock clock,
        IItemForecastReader itemForecasts,
        IConnectionReader connections,
        UnitsOpenToReaderLookup unitsOpenToReader)
        : ControllerBase
    {
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        [ProducesResponseType<List<DeliverySourceDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult GetDeliverySources(int portfolioId)
        {
            var unitOnItsConnection = units.UpperUnitOnItsConnection(connections, portfolioId);
            if (unitOnItsConnection == null)
            {
                return NotFound(DeliveryUnitWords.UnitNotFound(portfolioId));
            }

            // A connection whose connector cannot read remote delivery objects is answered with an empty
            // list rather than an error. Nothing is broken - this connection simply has nothing a date
            // could be bound to - and an empty list is what makes the extra tab disappear instead of
            // putting a tab in front of the user that can only fail.
            var provider = DeliverySourceProviderFor(unitOnItsConnection);
            if (provider == null)
            {
                return Ok(new List<DeliverySourceDto>());
            }

            var sources = provider.AvailableSources(unitOnItsConnection.Connection)
                .Select(source => new DeliverySourceDto(source.Key, source.DisplayName))
                .ToList();

            return Ok(sources);
        }

        /// <summary>
        /// Listing what an upper unit could bind to is the most expensive thing this feature does - a sweep of
        /// every project on the connection - and only a premium licence can act on the answer. The route is
        /// gated so that a request nobody's screen would ever make cannot drive that sweep against a
        /// customer's work tracking system anyway.
        /// </summary>
        [HttpGet("{sourceKey}/options")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        [ProducesResponseType<List<DeliverySourceOptionDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetOptions(int portfolioId, string sourceKey)
        {
            var unitOnItsConnection = units.UpperUnitOnItsConnection(connections, portfolioId);
            if (unitOnItsConnection == null)
            {
                return NotFound(DeliveryUnitWords.UnitNotFound(portfolioId));
            }

            var provider = ProviderOffering(unitOnItsConnection, sourceKey);
            if (provider == null)
            {
                return NotFound(DeliveryUnitWords.SourceNotOffered(portfolioId, sourceKey));
            }

            var options = await provider.GetOptions(unitOnItsConnection.Connection, sourceKey);

            return Ok(options
                .Select(option => new DeliverySourceOptionDto(
                    option.Id, option.Name, option.Date, option.Project.Key, option.Project.Name,
                    option.IsSelectable, option.BlockedBecause))
                .ToList());
        }

        [HttpPost("{sourceKey}/preview")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        [ProducesResponseType<DeliverySourcePreviewDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> Preview(int portfolioId, string sourceKey, [FromBody] PreviewDeliverySourceRequest request)
        {
            var unitOnItsConnection = units.UpperUnitOnItsConnection(connections, portfolioId);
            if (unitOnItsConnection == null)
            {
                return NotFound(DeliveryUnitWords.UnitNotFound(portfolioId));
            }

            if (ProviderOffering(unitOnItsConnection, sourceKey) == null)
            {
                return NotFound(DeliveryUnitWords.SourceNotOffered(portfolioId, sourceKey));
            }

            var previews = await deliverySourceResolver.ResolveForUpperUnit(unitOnItsConnection.Portfolio, unitOnItsConnection.Connection, sourceKey, [request.SourceReference], DeliverySourceSweepPurpose.Preview);
            if (!previews.TryGetValue(request.SourceReference, out var preview))
            {
                return CouldNotBeAsked(request.SourceReference);
            }

            // A source this upper unit matches nothing in is an answer to the question that was asked, not
            // a failed request, and it is answered with the reason the list came back empty. The rules
            // route next door returns 400 for its own empty list; copying that here would turn the state
            // this screen exists to explain into an error the client can only render as a failure.
            if (preview.Resolution is DeliverySourceResolution.Resolved resolved)
            {
                return Ok(await PreviewOf(resolved.Snapshot, preview));
            }

            return preview.Resolution switch
            {
                DeliverySourceResolution.NoDate noDate => BadRequest($"'{noDate.Name}' carries no date, so there is no date to preview"),
                DeliverySourceResolution.NotFound => NotFound($"The delivery source '{request.SourceReference}' no longer exists"),
                _ => CouldNotBeAsked(request.SourceReference),
            };
        }

        private ObjectResult CouldNotBeAsked(string sourceReference)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                $"The delivery source '{sourceReference}' could not be read right now");
        }

        private async Task<DeliverySourcePreviewDto> PreviewOf(DeliverySourceSnapshot snapshot, PortfolioSourcePreview preview)
        {
            return new DeliverySourcePreviewDto(
                snapshot.Name, snapshot.Date, await FeaturesComingAlong(preview.TrackedFeatures), EmptyReasonFor(preview));
        }

        private static DeliverySourcePreviewEmptyReason EmptyReasonFor(PortfolioSourcePreview preview)
        {
            if (preview.TrackedFeatures.Count > 0)
            {
                return DeliverySourcePreviewEmptyReason.None;
            }

            return preview.TaggedItemCount == 0
                ? DeliverySourcePreviewEmptyReason.NothingTaggedAgainstTheSource
                : DeliverySourcePreviewEmptyReason.TaggedWorkNotTrackedByThisPortfolio;
        }

        private async Task<List<FeatureDto>> FeaturesComingAlong(IReadOnlyList<Feature> features)
        {
            var forecasts = await itemForecasts.ForecastsOf([.. features.Select(feature => feature.Id).Distinct()], ForecastParts.Completion);
            var forecastWindowStart = clock.TodayAsUtcMidnight;
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

            var openToReader = await unitsOpenToReader.AmongTheUnitsOf(User, features, HttpContext?.RequestAborted ?? default);

            return features
                .Select(feature => new FeatureDto(
                    feature, forecasts[feature.Id], clock, blackoutPeriods,
                    feature.UpperUnits.Any(upperUnit => blockedItemService.IsBlocked(feature, upperUnit)), null, openToReader))
                .ToList();
        }

        private IDeliverySourceProvider? DeliverySourceProviderFor(PortfolioOnItsConnection unitOnItsConnection)
        {
            var connector = workTrackingConnectorFactory.GetWorkTrackingConnector(
                unitOnItsConnection.Connection.WorkTrackingSystem);

            return connector as IDeliverySourceProvider;
        }

        /// <summary>
        /// The connector behind this upper unit, but only if it says it offers the source that was asked
        /// for. Checked before the remote is called, so a hand-written request cannot make Lighthouse go
        /// and ask for something that does not exist and then report the resulting failure as if the
        /// remote were unwell.
        /// </summary>
        private IDeliverySourceProvider? ProviderOffering(PortfolioOnItsConnection unitOnItsConnection, string sourceKey)
        {
            var provider = DeliverySourceProviderFor(unitOnItsConnection);
            var offersIt = provider?.AvailableSources(unitOnItsConnection.Connection)
                .Any(source => source.Key == sourceKey) == true;

            return offersIt ? provider : null;
        }
    }
}
