using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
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
    public class LeafUnitCollectionEndpoints(
        IUnitReader unitReader,
        IPortfolioRepository upperUnitRepository,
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
        [NonAction]
        public async Task<IEnumerable<TeamDto>> All()
        {
            var leafUnitDtos = new List<TeamDto>();

            var allLeafUnits = unitReader.AllTeams();
            var leafUnitIds = allLeafUnits.Select(t => t.Id).ToArray();
            var readableLeafUnitIds = await rbacAdministrationService
                .GetReadableTeamIdsAsync(User, leafUnitIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var allUpperUnits = upperUnitRepository.AllWithoutForecasts().ToList();
            var upperUnitIds = allUpperUnits.Select(p => p.Id).ToArray();
            var featuresByUpperUnit = featureListReader.FeaturesOfPortfolios(upperUnitIds);
            var readableUpperUnitIds = await rbacAdministrationService
                .GetReadablePortfolioIdsAsync(User, upperUnitIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var effectiveReadableLeafUnitIds = readableLeafUnitIds ?? leafUnitIds;
            var readableLeafUnitIdSet = effectiveReadableLeafUnitIds.ToHashSet();
            var effectiveReadableUpperUnitIds = readableUpperUnitIds ?? upperUnitIds;
            var readableUpperUnitIdSet = effectiveReadableUpperUnitIds
                .ToHashSet();

            var capacities = (await leafCapacityStore.All(HttpContext?.RequestAborted ?? default)).ToDictionary(held => held.Team.Number);
            var refiningLeafUnits = refinementSettings.TeamsWithRefinementStates();

            foreach (var leafUnit in allLeafUnits.Where(leafUnit => readableLeafUnitIdSet.Contains(leafUnit.Id)))
            {
                var capacity = capacities.TryGetValue(leafUnit.Id, out var held)
                    ? held
                    : await leafCapacityStore.ForTeam(UnitId.ForTeam(leafUnit.Id), HttpContext?.RequestAborted ?? default);
                var leafUnitDto = leafUnit.CreateTeamDto(allUpperUnits, featuresByUpperUnit, capacity, clock.Today, refiningLeafUnits.Contains(leafUnit.Id), readableUpperUnitIdSet);
                var throughputSettings = capacity.ThroughputWindowOn(clock.Today);
                var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate);
                leafUnitDto.HasThroughputBlackoutOverlap = blackoutPeriods.HasOverlapWithDateRange(throughputSettings.StartDate, throughputSettings.EndDate);
                leafUnitDto.HasForecastFilter = forecastFilterRuleService.GetEffectiveRuleSet(capacity.ForecastFilterRuleSetJson) != null;

                leafUnitDtos.Add(leafUnitDto);
            }

            return leafUnitDtos;
        }

        [NonAction]
        public async Task<ActionResult> RefreshAll(CancellationToken cancellationToken)
        {
            var leafUnits = unitReader.AllTeams();
            var upperUnitIds = featureWork.GetPortfolioIdsForTeams(leafUnits.Select(leafUnit => leafUnit.Id).ToList());
            await fingerprintStore.Invalidate([.. upperUnitIds.Select(UnitId.ForPortfolio)], cancellationToken);

            foreach (var leafUnit in leafUnits)
            {
                unitRefresh.TriggerUpdate(UnitId.ForTeam(leafUnit.Id));
            }

            return Ok();
        }

        [NonAction]
        public async Task<ActionResult<TeamSettingDto>> Create(TeamSettingDto leafUnitSetting, CancellationToken cancellationToken = default)
        {
            var baselineValidation = BaselineValidationService.Validate(
                leafUnitSetting.ProcessBehaviourChartBaselineStartDate,
                leafUnitSetting.ProcessBehaviourChartBaselineEndDate,
                leafUnitSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            var connection = connectionReader.Find(leafUnitSetting.WorkTrackingSystemConnectionId);
            leafUnitSetting.Id = 0;
            var newLeafUnit = new Team { WorkTrackingSystemConnectionId = leafUnitSetting.WorkTrackingSystemConnectionId };

            // A connection that is not stored holds no default.
            var newLeafUnitOnItsConnection = new TeamOnItsConnection(newLeafUnit, connection ?? new WorkTrackingSystemConnection { Id = newLeafUnit.WorkTrackingSystemConnectionId });
            var canUsePremiumFeatures = licenseService.CanUsePremiumFeatures();
            if (TeamSettingsChecks.RefusalOf(this, ownerSettingRefusals, forecastFilterRuleService, blockedItemService,
                    new TeamToCheck(null, newLeafUnitOnItsConnection, connection, canUsePremiumFeatures, null), leafUnitSetting, out var built) is { } refusal)
            {
                return refusal;
            }

            newLeafUnitOnItsConnection.SyncTeamWithTeamSettings(leafUnitSetting, built!);
            if (newLeafUnitOnItsConnection.RefinementSettingsAsSaved(leafUnitSetting, null) is { } refinement)
            {
                refinementSettings.Stage(newLeafUnit, refinement);
            }

            if (!canUsePremiumFeatures)
            {
                var csvWorkTrackingSystems = connectionReader.All()
                    .Where(wts => wts.WorkTrackingSystem == WorkTrackingSystems.Csv)
                    .Select(wts => wts.Id)
                    .ToHashSet();

                if (csvWorkTrackingSystems.Contains(leafUnitSetting.WorkTrackingSystemConnectionId)
                    && unitReader.AllTeams().Any(t => csvWorkTrackingSystems.Contains(t.WorkTrackingSystemConnectionId)))
                {
                    return StatusCode(StatusCodes.Status403Forbidden, new
                    {
                        Message = "Only 1 Team with the CSV Provider is allowed - Use the licensed version to get unlimited Teams."
                    });
                }
            }

            // Keyed through the new Team, so the create's own save gives the capacity the Team's id.
            if (await leafCapacityStore.StageForNewTeam(newLeafUnit, leafUnitSetting.RequestedCapacity(), cancellationToken) is CapacityStaging.FeatureWipRefused featureWipRefused)
            {
                return ownerSettingRefusals.FeatureWipRefused(this, featureWipRefused);
            }

            if (await unitLifecycle.CreateTeam(newLeafUnit, cancellationToken) is UnitSaveOutcome.ItemTypeNotMapped refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused);
            }

            await rbacAdministrationService.EnsureCreatorTeamAdminAsync(User, newLeafUnit.Id, cancellationToken);

            var capacity = await leafCapacityStore.ForTeam(UnitId.ForTeam(newLeafUnit.Id), cancellationToken);
            var leafUnitSettingDto = new TeamSettingDto(newLeafUnitOnItsConnection, capacity, clock.Today, refinementSettings.Of(newLeafUnit.Id));
            return Ok(leafUnitSettingDto);
        }

        [NonAction]
        public async Task<ActionResult<object>> Validate(TeamSettingDto leafUnitSettingDto, CancellationToken cancellationToken = default)
        {
            var workTrackingSystem = connectionReader.Find(leafUnitSettingDto.WorkTrackingSystemConnectionId);
            if (workTrackingSystem == null)
            {
                return NotFound();
            }

            var refinementErrors = RefinementSettingsValidator.ValidateSettings(leafUnitSettingDto, null);
            if (refinementErrors.Count > 0)
            {
                return BadRequest(refinementErrors);
            }

            var leafUnit = new Team { WorkTrackingSystemConnectionId = leafUnitSettingDto.WorkTrackingSystemConnectionId };
            var leafUnitOnItsConnection = new TeamOnItsConnection(leafUnit, workTrackingSystem);
            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Team, leafUnitOnItsConnection, workTrackingSystem, leafUnitSettingDto) is { } settingRefusal)
            {
                return settingRefusal;
            }

            leafUnitOnItsConnection.SyncTeamWithTeamSettings(leafUnitSettingDto);

            if (await unitItemTypes.Validate(leafUnit, cancellationToken) is { } refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, refused);
            }

            var workItemService = workTrackingConnectorFactory.GetWorkTrackingConnector(workTrackingSystem.WorkTrackingSystem);

            var validationResult = await workItemService.ValidateTeamSettings(leafUnitOnItsConnection);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult);
            }

            return Ok(validationResult);
        }
    }
}
