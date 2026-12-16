using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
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
    // S107 (too many constructor parameters): the Feature ordering seam and the Parent sources refusals each
    // take one place - see PortfolioController.
#pragma warning disable S107
    public class UpperUnitCollectionEndpoints(
        IPortfolioRepository upperUnitRepository,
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
        IFeatureListReader featureListReader,
        IUpperItemOutlookReader upperItemOutlooks,
        IOrganisationStructureQuery? structureQuery = null)
        : ControllerBase
#pragma warning restore S107
    {
        [NonAction]
        public async Task<IEnumerable<PortfolioDto>> All() => await ListedOn(LevelId.Portfolio);

        /// <summary>The upper units created on this level, as far as the caller may read them; null when the organization holds no such level.</summary>
        [NonAction]
        public async Task<IEnumerable<PortfolioDto>?> All(LevelId level)
            => await structureQuery.HoldsTheUpperLevel(level, HttpContext?.RequestAborted ?? default) ? await ListedOn(level) : null;

        private async Task<IEnumerable<PortfolioDto>> ListedOn(LevelId level)
        {
            var upperUnitDtos = new List<PortfolioDto>();

            var allUpperUnits = upperUnitRepository.AllWithoutForecasts().Where(upperUnit => LevelId.Of(upperUnit) == level).ToList();
            var upperUnitIds = allUpperUnits.Select(p => p.Id).ToArray();
            var readableUpperUnitIds = await rbacAdministrationService
                .GetReadableUpperUnitIdsAsync(User, upperUnitIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var readableUpperUnitIdSet = (readableUpperUnitIds ?? upperUnitIds).ToHashSet();
            var featuresByUpperUnit = featureListReader.FeaturesOfUpperUnits([.. allUpperUnits.Select(p => p.Id)]);
            var leafUnitsByItem = await upperItemOutlooks.LeafUnitsWorkingOnEach([.. featuresByUpperUnit.Values.SelectMany(features => features).Select(feature => feature.Id).Distinct()]);
            var leafUnitsByUpperUnit = featuresByUpperUnit.ToDictionary(
                held => held.Key,
                held => (IReadOnlyCollection<int>)[.. held.Value.SelectMany(feature => leafUnitsByItem.GetValueOrDefault(feature.Id) ?? []).Distinct()]);

            var leafUnitIds = leafUnitsByUpperUnit.Values.SelectMany(ids => ids).Distinct().ToArray();
            var unitNames = unitReader.NamesOf(leafUnitIds);
            var readableLeafUnitIdSet = await rbacAdministrationService
                .GetReadableTeamIdsAsync(User, leafUnitIds, HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);
            var effectiveReadableLeafUnitIds = (readableLeafUnitIdSet ?? leafUnitIds)
                .ToHashSet();

            var sizeGuesses = await defaultSizeGuessStore.All(HttpContext?.RequestAborted ?? default);

            foreach (var upperUnit in allUpperUnits.Where(upperUnit => readableUpperUnitIdSet.Contains(upperUnit.Id)))
            {
                var upperUnitDto = new PortfolioDto(upperUnit, featuresByUpperUnit[upperUnit.Id], leafUnitsByUpperUnit[upperUnit.Id], featureOrdering, unitNames, sizeGuesses[UnitId.ForPortfolio(upperUnit.Id)], effectiveReadableLeafUnitIds);
                upperUnitDtos.Add(upperUnitDto);
            }

            return upperUnitDtos;
        }

        [NonAction]
        public async Task<ActionResult> RefreshAll(CancellationToken cancellationToken)
        {
            var upperUnits = unitReader.AllPortfolios();
            await fingerprintStore.Invalidate([.. upperUnits.Select(upperUnit => UnitId.ForPortfolio(upperUnit.Id))], cancellationToken);

            foreach (var upperUnit in upperUnits)
            {
                unitRefresh.TriggerUpdate(UnitId.ForPortfolio(upperUnit.Id));
            }

            return Ok();
        }

        /// <summary>Creates a Portfolio through the old address, which names no level, so a missing level is told as removed.</summary>
        [NonAction]
        public Task<ActionResult<PortfolioSettingDto>> Create(PortfolioSettingDto upperUnitSetting, CancellationToken cancellationToken = default)
            => Created(LevelId.Portfolio, upperUnitSetting, () => ownerSettingRefusals.LevelRemoved(this), cancellationToken);

        /// <summary>Creates an upper unit on the level its address names, which is not found when the organization does not hold it.</summary>
        [NonAction]
        public Task<ActionResult<PortfolioSettingDto>> Create(LevelId level, PortfolioSettingDto upperUnitSetting, CancellationToken cancellationToken = default)
            => Created(level, upperUnitSetting, () => NotFound(), cancellationToken);

        // Only a unit right above the leaf units guesses a default size.
        private async Task<ActionResult<PortfolioSettingDto>> Created(LevelId level, PortfolioSettingDto upperUnitSetting, Func<ActionResult> whenTheLevelIsMissing, CancellationToken cancellationToken)
        {
            var baselineValidation = BaselineValidationService.Validate(
                upperUnitSetting.ProcessBehaviourChartBaselineStartDate,
                upperUnitSetting.ProcessBehaviourChartBaselineEndDate,
                upperUnitSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            upperUnitSetting.Id = 0;

            var newUpperUnit = new Portfolio { WorkTrackingSystemConnectionId = upperUnitSetting.WorkTrackingSystemConnectionId };
            var connection = connectionReader.Find(upperUnitSetting.WorkTrackingSystemConnectionId);
            var startsGuessingTheSize = connection is not null && newUpperUnit.StartOnConnection(connection);

            // A connection that is not stored holds no default.
            var newUpperUnitOnItsConnection = new PortfolioOnItsConnection(newUpperUnit, connection ?? new WorkTrackingSystemConnection { Id = newUpperUnit.WorkTrackingSystemConnectionId });
            if (PortfolioSettingsChecks.RefusalOf(this, ownerSettingRefusals, blockedItemService,
                    new PortfolioToCheck(null, newUpperUnitOnItsConnection, connection), upperUnitSetting, out var built) is { } refusal)
            {
                return refusal;
            }

            newUpperUnitOnItsConnection.SyncWithPortfolioSettings(upperUnitSetting, unitReader, built!);
            var sizeGuess = upperUnitSetting.ToDefaultSizeGuess() with { InfersDefaultFeatureSize = upperUnitSetting.InfersDefaultFeatureSize ?? startsGuessingTheSize };
            if (level.IsUpper)
            {
                newUpperUnit.PlaceOnUpperLevel(level);
            }

            await defaultSizeGuessStore.StageForNewPortfolio(newUpperUnit, sizeGuess, cancellationToken);

            var outcome = await unitLifecycle.CreateUpperUnit(level, newUpperUnit, cancellationToken);
            if (outcome is UnitSaveOutcome.ItemTypeNotMapped refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.PortfolioItemTypeNotOnLevel, refused);
            }

            if (outcome is UnitSaveOutcome.LevelNotFound or UnitSaveOutcome.LevelRemoved)
            {
                return whenTheLevelIsMissing();
            }

            if (outcome is UnitSaveOutcome.ChangedMeanwhile)
            {
                return this.LevelsChangedMeanwhile();
            }

            await rbacAdministrationService.EnsureCreatorPortfolioAdminAsync(User, newUpperUnit.Id, cancellationToken);

            return Ok(newUpperUnitOnItsConnection.ToPortfolioSettingDto(sizeGuess, [], UnitNames.None));
        }

        /// <summary>Checks a Portfolio through the old address, which names no level, so its types are checked against the Portfolio level.</summary>
        [NonAction]
        public Task<ActionResult<object>> Validate(PortfolioSettingDto upperUnitSettingDto, CancellationToken cancellationToken = default)
            => Validate(LevelId.Portfolio, upperUnitSettingDto, cancellationToken);

        /// <summary>Checks an upper unit as it would be created on the level its address names, so its types are those that level lists.</summary>
        [NonAction]
        public async Task<ActionResult<object>> Validate(LevelId level, PortfolioSettingDto upperUnitSettingDto, CancellationToken cancellationToken = default)
        {
            var workTrackingSystem = connectionReader.Find(upperUnitSettingDto.WorkTrackingSystemConnectionId);
            if (workTrackingSystem == null)
            {
                return NotFound();
            }

            var upperUnit = new Portfolio { WorkTrackingSystemConnectionId = upperUnitSettingDto.WorkTrackingSystemConnectionId };
            var upperUnitOnItsConnection = new PortfolioOnItsConnection(upperUnit, workTrackingSystem);
            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Portfolio, upperUnitOnItsConnection, workTrackingSystem, upperUnitSettingDto) is { } settingRefusal)
            {
                return settingRefusal;
            }

            upperUnitOnItsConnection.SyncWithPortfolioSettings(upperUnitSettingDto, unitReader);
            upperUnit.PlaceOnUpperLevel(level);

            if (await unitItemTypes.Validate(upperUnit, cancellationToken) is { } refused)
            {
                return this.ItemTypeNotOnLevel(UnitRefusals.PortfolioItemTypeNotOnLevel, refused);
            }

            var workItemService = workTrackingConnectorFactory.GetWorkTrackingConnector(workTrackingSystem.WorkTrackingSystem);

            var validationResult = await workItemService.ValidatePortfolioSettings(upperUnitOnItsConnection);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult);
            }

            return Ok(validationResult);
        }
    }
}
