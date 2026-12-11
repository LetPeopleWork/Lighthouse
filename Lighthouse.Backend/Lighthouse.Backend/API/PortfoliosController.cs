using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    // S107 (too many constructor parameters): the Feature ordering seam and the Parent sources refusals each
    // take one place - see PortfolioController.
#pragma warning disable S107
    public class PortfoliosController(
        IPortfolioRepository portfolioRepository,
        IUnitReader unitReader,
        IUnitRefresh unitRefresh,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        IConnectionReader connectionReader,
        IRbacAdministrationService rbacAdministrationService,
        IFeatureOrdering featureOrdering,
        IUnitLifecycle unitLifecycle,
        IUnitItemTypes unitItemTypes,
        ILighthouseClock clock,
        OwnerSettingRefusals ownerSettingRefusals,
        IBlockedItemService blockedItemService,
        IForecastInputFingerprintStore fingerprintStore,
        IDefaultSizeGuessStore defaultSizeGuessStore,
        IFeatureListReader featureListReader)
        : ControllerBase
#pragma warning restore S107
    {
        [CheckedInHandler("Returns only the Portfolios, and the Teams in them, that the caller may read.")]
        [HttpGet]
        public async Task<IEnumerable<PortfolioDto>> GetPortfolios()
        {
            var portfolioDtos = new List<PortfolioDto>();

            var allPortfolios = portfolioRepository.AllWithoutForecasts();
            var portfolioIds = allPortfolios.Select(p => p.Id).ToArray();
            var readablePortfolioIds = await rbacAdministrationService
                .GetReadablePortfolioIdsAsync(User, portfolioIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var readablePortfolioIdSet = (readablePortfolioIds ?? portfolioIds).ToHashSet();
            var featuresByPortfolio = featureListReader.FeaturesOfPortfolios([.. allPortfolios.Select(p => p.Id)]);
            var teamIds = featuresByPortfolio.Values.SelectMany(Feature.LeafUnitIdsOf).Distinct().ToArray();
            var unitNames = unitReader.NamesOf(teamIds);
            var readableTeamIdSet = await rbacAdministrationService
                .GetReadableTeamIdsAsync(User, teamIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var effectiveReadableTeamIds = (readableTeamIdSet ?? teamIds)
                .ToHashSet();

            var sizeGuesses = await defaultSizeGuessStore.All(HttpContext?.RequestAborted ?? default);

            foreach (var portfolio in allPortfolios.Where(portfolio => readablePortfolioIdSet.Contains(portfolio.Id)))
            {
                var portfolioDto = new PortfolioDto(portfolio, featuresByPortfolio[portfolio.Id], featureOrdering, unitNames, sizeGuesses.TryGetValue(UnitId.ForPortfolio(portfolio.Id), out var sizeGuess) ? sizeGuess : await defaultSizeGuessStore.For(UnitId.ForPortfolio(portfolio.Id), HttpContext?.RequestAborted ?? default), effectiveReadableTeamIds);
                portfolioDtos.Add(portfolioDto);
            }

            return portfolioDtos;
        }

        [HttpPost("refresh-all")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> UpdateAllPortfolios(CancellationToken cancellationToken)
        {
            var portfolios = unitReader.AllPortfolios();
            await fingerprintStore.Invalidate([.. portfolios.Select(portfolio => UnitId.ForPortfolio(portfolio.Id))], cancellationToken);

            foreach (var portfolio in portfolios)
            {
                unitRefresh.TriggerUpdate(UnitId.ForPortfolio(portfolio.Id));
            }

            return Ok();
        }

        [HttpPost]
        [LicenseGuard(CheckPortfolioConstraint = true, PortfolioLimitOverride = 0)]
        [RbacGuard(RbacGuardRequirement.CanCreatePortfolio)]
        public async Task<ActionResult<PortfolioSettingDto>> CreatePortfolio(PortfolioSettingDto portfolioSetting, CancellationToken cancellationToken = default)
        {
            var baselineValidation = BaselineValidationService.Validate(
                portfolioSetting.ProcessBehaviourChartBaselineStartDate,
                portfolioSetting.ProcessBehaviourChartBaselineEndDate,
                portfolioSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            portfolioSetting.Id = 0;

            var newPortfolio = new Portfolio { WorkTrackingSystemConnectionId = portfolioSetting.WorkTrackingSystemConnectionId };
            var connection = connectionReader.Find(portfolioSetting.WorkTrackingSystemConnectionId);
            var startsGuessingTheSize = connection is not null && newPortfolio.StartOnConnection(connection);

            // A connection that is not stored holds no default.
            var newPortfolioOnItsConnection = new PortfolioOnItsConnection(newPortfolio, connection ?? new WorkTrackingSystemConnection { Id = newPortfolio.WorkTrackingSystemConnectionId });
            if (PortfolioSettingsChecks.RefusalOf(this, ownerSettingRefusals, blockedItemService,
                    new PortfolioToCheck(null, newPortfolioOnItsConnection, connection), portfolioSetting, out var built) is { } refusal)
            {
                return refusal;
            }

            newPortfolioOnItsConnection.SyncWithPortfolioSettings(portfolioSetting, unitReader, built!);
            var sizeGuess = portfolioSetting.ToDefaultSizeGuess(startsGuessingTheSize);
            await defaultSizeGuessStore.StageForNewPortfolio(newPortfolio, sizeGuess, cancellationToken);

            var outcome = await unitLifecycle.CreatePortfolio(newPortfolio, cancellationToken);
            if (outcome is UnitSaveOutcome.ItemTypeNotMapped refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.PortfolioItemTypeNotOnLevel, refused);
            }

            if (outcome is UnitSaveOutcome.LevelRemoved)
            {
                return ownerSettingRefusals.LevelRemoved(this);
            }

            if (outcome is UnitSaveOutcome.ChangedMeanwhile)
            {
                return this.LevelsChangedMeanwhile();
            }

            await rbacAdministrationService.EnsureCreatorPortfolioAdminAsync(User, newPortfolio.Id, cancellationToken);

            return Ok(newPortfolioOnItsConnection.ToPortfolioSettingDto(sizeGuess, [], UnitNames.None));
        }

        [HttpPost("validate")]
        [LicenseGuard(CheckPortfolioConstraint = true)]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin)]
        public async Task<ActionResult<object>> ValidatePortfolioSettings(PortfolioSettingDto portfolioSettingDto, CancellationToken cancellationToken = default)
        {
            var workTrackingSystem = connectionReader.Find(portfolioSettingDto.WorkTrackingSystemConnectionId);
            if (workTrackingSystem == null)
            {
                return NotFound();
            }

            var portfolio = new Portfolio { WorkTrackingSystemConnectionId = portfolioSettingDto.WorkTrackingSystemConnectionId };
            var portfolioOnItsConnection = new PortfolioOnItsConnection(portfolio, workTrackingSystem);
            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Portfolio, portfolioOnItsConnection, workTrackingSystem, portfolioSettingDto) is { } settingRefusal)
            {
                return settingRefusal;
            }

            portfolioOnItsConnection.SyncWithPortfolioSettings(portfolioSettingDto, unitReader);

            if (await unitItemTypes.Validate(portfolio, cancellationToken) is { } refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.PortfolioItemTypeNotOnLevel, refused);
            }

            var workItemService = workTrackingConnectorFactory.GetWorkTrackingConnector(workTrackingSystem.WorkTrackingSystem);

            var validationResult = await workItemService.ValidatePortfolioSettings(portfolioOnItsConnection);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult);
            }

            return Ok(validationResult);
        }
    }
}
