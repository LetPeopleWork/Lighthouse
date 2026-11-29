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
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    public class TeamsController(
        IRepository<Team> teamRepository,
        IPortfolioRepository portfolioRepository,
        IRepository<WorkTrackingSystemConnection> workTrackingSystemConnectionRepository,
        ITeamUpdater teamUpdateService,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        ILicenseService licenseService,
        IBlackoutPeriodService blackoutPeriodService,
        IRbacAdministrationService rbacAdministrationService,
        IForecastFilterRuleService forecastFilterRuleService,
        IUnitLifecycle unitLifecycle,
        IUnitItemTypes unitItemTypes,
        ILighthouseClock clock,
        OwnerSettingRefusals ownerSettingRefusals,
        ILeafCapacityStore leafCapacityStore,
        IForecastInputFingerprintStore fingerprintStore)
        : ControllerBase
    {
        [CheckedInHandler("Returns only the Teams, and the Portfolios they work for, that the caller may read.")]
        [HttpGet]
        public async Task<IEnumerable<TeamDto>> GetTeams()
        {
            var teamDtos = new List<TeamDto>();

            var allTeams = teamRepository.GetAll().ToList();
            var teamIds = allTeams.Select(t => t.Id).ToArray();
            var readableTeamIds = await rbacAdministrationService
                .GetReadableTeamIdsAsync(User, teamIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var allPortfolios = portfolioRepository.AllWithoutForecasts().ToList();
            var portfolioIds = allPortfolios.Select(p => p.Id).ToArray();
            var readablePortfolioIdSet = await rbacAdministrationService
                .GetReadablePortfolioIdsAsync(User, portfolioIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var effectiveReadableTeamIds = readableTeamIds ?? teamIds;
            var readableTeamIdSet = effectiveReadableTeamIds.ToHashSet();
            var effectiveReadablePortfolioIds = readablePortfolioIdSet ?? portfolioIds;
            var readablePortfolioIdsSet = effectiveReadablePortfolioIds
                .ToHashSet();

            foreach (var team in allTeams.Where(team => readableTeamIdSet.Contains(team.Id)))
            {
                var teamDto = team.CreateTeamDto(allPortfolios, clock.Today, readablePortfolioIdsSet);
                var throughputSettings = team.GetThroughputSettings(clock.Today);
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasThroughputBlackoutOverlap = blackoutPeriods.HasOverlapWithDateRange(throughputSettings.StartDate, throughputSettings.EndDate);
                teamDto.HasForecastFilter = forecastFilterRuleService.GetEffectiveRuleSet(team) != null;

                teamDtos.Add(teamDto);
            }

            return teamDtos;
        }

        [HttpPost("update-all")]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> UpdateAllTeams(CancellationToken cancellationToken)
        {
            var teams = teamRepository.GetAll().ToList();
            var portfolioIds = portfolioRepository.GetPortfolioIdsForTeams(teams.Select(team => team.Id).ToList());
            await fingerprintStore.Invalidate([.. portfolioIds.Select(UnitId.ForPortfolio)], cancellationToken);

            foreach (var team in teams)
            {
                teamUpdateService.TriggerUpdate(team.Id);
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

            var stateMappingValidation = StateMappingValidator.ValidateSettings(teamSetting);
            if (!stateMappingValidation.IsValid)
            {
                return BadRequest(stateMappingValidation.Errors);
            }

            var refinementErrors = RefinementSettingsValidator.ValidateSettings(teamSetting, null);
            if (refinementErrors.Count > 0)
            {
                return BadRequest(refinementErrors);
            }

            if (!ThroughputHistoryValidator.IsValid(teamSetting))
            {
                return BadRequest(ThroughputHistoryValidator.ErrorMessage);
            }

            var stageRuleError = ValidateStageRulesForNewTeam(teamSetting);
            if (stageRuleError is not null)
            {
                return BadRequest(stageRuleError);
            }

            teamSetting.Id = 0;
            var newTeam = new Team();
            if (workTrackingSystemConnectionRepository.GetById(teamSetting.WorkTrackingSystemConnectionId) is { } connection)
            {
                newTeam.WorkTrackingSystemConnection = connection;
            }

            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Team, newTeam, teamSetting) is { } settingRefusal)
            {
                return settingRefusal;
            }

            newTeam.SyncTeamWithTeamSettings(teamSetting);

            if (!licenseService.CanUsePremiumFeatures())
            {
                var existingCsvTeams = teamRepository.GetAll()
                    .Where(t => t.WorkTrackingSystemConnection.WorkTrackingSystem == WorkTrackingSystems.Csv);

                var csvWorkTrackingSystems = workTrackingSystemConnectionRepository.GetAll()
                    .Where(wts => wts.WorkTrackingSystem == WorkTrackingSystems.Csv)
                    .Select(wts => wts.Id);

                if (csvWorkTrackingSystems.Contains(teamSetting.WorkTrackingSystemConnectionId) && existingCsvTeams.Any())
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

            var teamSettingDto = new TeamSettingDto(newTeam, clock.Today);
            return Ok(teamSettingDto);
        }

        // The fields a stage rule may name come from the connection the new Team will use; an unknown
        // connection offers no additional fields.
        private string? ValidateStageRulesForNewTeam(TeamSettingDto teamSetting)
        {
            var stageRules = teamSetting.Refinement?.StageRules;
            if (stageRules is null)
            {
                return null;
            }

            var connection = workTrackingSystemConnectionRepository.GetById(teamSetting.WorkTrackingSystemConnectionId);
            var newTeam = new Team { WorkTrackingSystemConnection = connection ?? new WorkTrackingSystemConnection() };

            return RuleSetValidation.ValidateStageRules(stageRules, newTeam, forecastFilterRuleService);
        }

        [HttpPost("validate")]
        [LicenseGuard(CheckTeamConstraint = true)]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin)]
        public async Task<ActionResult<object>> ValidateTeamSettings(TeamSettingDto teamSettingDto, CancellationToken cancellationToken = default)
        {
            var workTrackingSystem = workTrackingSystemConnectionRepository.GetById(teamSettingDto.WorkTrackingSystemConnectionId);
            if (workTrackingSystem == null)
            {
                return NotFound();
            }

            var refinementErrors = RefinementSettingsValidator.ValidateSettings(teamSettingDto, null);
            if (refinementErrors.Count > 0)
            {
                return BadRequest(refinementErrors);
            }

            var team = new Team { WorkTrackingSystemConnection = workTrackingSystem };
            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Team, team, teamSettingDto) is { } settingRefusal)
            {
                return settingRefusal;
            }

            team.SyncTeamWithTeamSettings(teamSettingDto);

            if (await unitItemTypes.Validate(team, cancellationToken) is { } refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused);
            }

            var workItemService = workTrackingConnectorFactory.GetWorkTrackingConnector(team.WorkTrackingSystemConnection.WorkTrackingSystem);

            var validationResult = await workItemService.ValidateTeamSettings(team);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult);
            }

            return Ok(validationResult);
        }
    }
}
