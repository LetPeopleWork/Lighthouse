using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    public class TeamsController(
        IUnitReader unitReader,
        IPortfolioRepository portfolioRepository,
        IConnectionReader connectionReader,
        IUnitRefresh unitRefresh,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        ILicenseService licenseService,
        IBlackoutPeriodService blackoutPeriodService,
        IRbacAdministrationService rbacAdministrationService,
        IForecastFilterRuleService forecastFilterRuleService,
        IBlockedItemService blockedItemService,
        IUnitLifecycle unitLifecycle,
        IUnitItemTypes unitItemTypes,
        ILighthouseClock clock,
        OwnerSettingRefusals ownerSettingRefusals,
        ILeafCapacityStore leafCapacityStore,
        IForecastInputFingerprintStore fingerprintStore,
        IFeatureListReader featureListReader,
        IFeatureWorkReader featureWork,
        IRefinementSettingsStore refinementSettings)
        : ControllerBase
    {
        [CheckedInHandler("Returns only the Teams, and the Portfolios they work for, that the caller may read.")]
        [HttpGet]
        public async Task<IEnumerable<TeamDto>> GetTeams()
        {
            var teamDtos = new List<TeamDto>();

            var allTeams = unitReader.AllTeams();
            var teamIds = allTeams.Select(t => t.Id).ToArray();
            var readableTeamIds = await rbacAdministrationService
                .GetReadableTeamIdsAsync(User, teamIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var allPortfolios = portfolioRepository.AllWithoutForecasts().ToList();
            var portfolioIds = allPortfolios.Select(p => p.Id).ToArray();
            var featuresByPortfolio = featureListReader.FeaturesOfPortfolios(portfolioIds);
            var readablePortfolioIdSet = await rbacAdministrationService
                .GetReadablePortfolioIdsAsync(User, portfolioIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var effectiveReadableTeamIds = readableTeamIds ?? teamIds;
            var readableTeamIdSet = effectiveReadableTeamIds.ToHashSet();
            var effectiveReadablePortfolioIds = readablePortfolioIdSet ?? portfolioIds;
            var readablePortfolioIdsSet = effectiveReadablePortfolioIds
                .ToHashSet();

            var capacities = (await leafCapacityStore.All(HttpContext?.RequestAborted ?? default)).ToDictionary(held => held.Team.Number);
            var refiningTeams = refinementSettings.TeamsWithRefinementStates();

            foreach (var team in allTeams.Where(team => readableTeamIdSet.Contains(team.Id)))
            {
                var capacity = capacities.TryGetValue(team.Id, out var held)
                    ? held
                    : await leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id), HttpContext?.RequestAborted ?? default);
                var teamDto = team.CreateTeamDto(allPortfolios, featuresByPortfolio, capacity, clock.Today, refiningTeams.Contains(team.Id), readablePortfolioIdsSet);
                var throughputSettings = capacity.ThroughputWindowOn(clock.Today);
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasThroughputBlackoutOverlap = blackoutPeriods.HasOverlapWithDateRange(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasForecastFilter = forecastFilterRuleService.GetEffectiveRuleSet(capacity.ForecastFilterRuleSetJson) != null;

                teamDtos.Add(teamDto);
            }

            return teamDtos;
        }

        [HttpPost("update-all")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> UpdateAllTeams(CancellationToken cancellationToken)
        {
            var teams = unitReader.AllTeams();
            var portfolioIds = featureWork.GetPortfolioIdsForTeams(teams.Select(team => team.Id).ToList());
            await fingerprintStore.Invalidate([.. portfolioIds.Select(UnitId.ForPortfolio)], cancellationToken);

            foreach (var team in teams)
            {
                unitRefresh.TriggerUpdate(UnitId.ForTeam(team.Id));
            }

            return Ok();
        }

        [HttpPost]
        [LicenseGuard(CheckTeamConstraint = true, TeamLimitOverride = 2)]
        [RbacGuard(RbacGuardRequirement.CanCreateTeam)]
        public async Task<ActionResult<TeamSettingDto>> CreateTeam(TeamSettingDto teamSetting, CancellationToken cancellationToken = default)
        {
            var baselineValidation = BaselineValidationService.Validate(
                teamSetting.ProcessBehaviourChartBaselineStartDate,
                teamSetting.ProcessBehaviourChartBaselineEndDate,
                teamSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            var connection = connectionReader.Find(teamSetting.WorkTrackingSystemConnectionId);
            teamSetting.Id = 0;
            var newTeam = new Team { WorkTrackingSystemConnectionId = teamSetting.WorkTrackingSystemConnectionId };

            // A connection that is not stored holds no default.
            var newTeamOnItsConnection = new TeamOnItsConnection(newTeam, connection ?? new WorkTrackingSystemConnection { Id = newTeam.WorkTrackingSystemConnectionId });
            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();
            if (TeamSettingsChecks.RefusalOf(this, ownerSettingRefusals, forecastFilterRuleService, blockedItemService,
                    new TeamToCheck(null, newTeamOnItsConnection, connection, canUsePremiumFeatures, null), teamSetting, out var built) is { } refusal)
            {
                return refusal;
            }

            newTeamOnItsConnection.SyncTeamWithTeamSettings(teamSetting, built!);
            if (newTeamOnItsConnection.RefinementSettingsAsSaved(teamSetting, null) is { } refinement)
            {
                refinementSettings.Stage(newTeam, refinement);
            }

            if (!canUsePremiumFeatures)
            {
                var csvWorkTrackingSystems = connectionReader.All()
                    .Where(wts => wts.WorkTrackingSystem == WorkTrackingSystems.Csv)
                    .Select(wts => wts.Id)
                    .ToHashSet();

                if (csvWorkTrackingSystems.Contains(teamSetting.WorkTrackingSystemConnectionId)
                    && unitReader.AllTeams().Any(t => csvWorkTrackingSystems.Contains(t.WorkTrackingSystemConnectionId)))
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new
                    {
                        Message = "Only 1 Team with the CSV Provider is allowed - Use the licensed version to get unlimited Teams."
                    });
                }
            }

            // Keyed through the new Team, so the create's own save gives the capacity the Team's id.
            if (await leafCapacityStore.StageForNewTeam(newTeam, teamSetting.RequestedCapacity(), cancellationToken) is CapacityStaging.FeatureWipRefused featureWipRefused)
            {
                return ownerSettingRefusals.FeatureWipRefused(this, featureWipRefused);
            }

            if (await unitLifecycle.CreateTeam(newTeam, cancellationToken) is UnitSaveOutcome.ItemTypeNotMapped refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused);
            }

            await rbacAdministrationService.EnsureCreatorTeamAdminAsync(User, newTeam.Id, cancellationToken);

            var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(newTeam.Id), cancellationToken);
            var teamSettingDto = new TeamSettingDto(newTeamOnItsConnection, capacity, clock.Today, refinementSettings.Of(newTeam.Id));
            return Ok(teamSettingDto);
        }

        [HttpPost("validate")]
        [LicenseGuard(CheckTeamConstraint = true)]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin)]
        public async Task<ActionResult<object>> ValidateTeamSettings(TeamSettingDto teamSettingDto, CancellationToken cancellationToken = default)
        {
            var workTrackingSystem = connectionReader.Find(teamSettingDto.WorkTrackingSystemConnectionId);
            if (workTrackingSystem == null)
            {
                return NotFound();
            }

            var refinementErrors = RefinementSettingsValidator.ValidateSettings(teamSettingDto, null);
            if (refinementErrors.Count > 0)
            {
                return BadRequest(refinementErrors);
            }

            var team = new Team { WorkTrackingSystemConnectionId = teamSettingDto.WorkTrackingSystemConnectionId };
            var teamOnItsConnection = new TeamOnItsConnection(team, workTrackingSystem);
            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Team, teamOnItsConnection, workTrackingSystem, teamSettingDto) is { } settingRefusal)
            {
                return settingRefusal;
            }

            teamOnItsConnection.SyncTeamWithTeamSettings(teamSettingDto);

            if (await unitItemTypes.Validate(team, cancellationToken) is { } refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused);
            }

            var workItemService = workTrackingConnectorFactory.GetWorkTrackingConnector(workTrackingSystem.WorkTrackingSystem);

            var validationResult = await workItemService.ValidateTeamSettings(teamOnItsConnection);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult);
            }

            return Ok(validationResult);
        }
    }
}
