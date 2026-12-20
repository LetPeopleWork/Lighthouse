using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.API
{
    // S107 (too many constructor parameters): two of them are single seams. Building an ordering comparer
    // anywhere else is how two screens end up sorting differently, and the Parent sources refusals must
    // read the same way for every Team and Portfolio save, so callers are handed each one rather than
    // allowed to construct their own.
#pragma warning disable S107, S6960
    public class UpperUnitEndpoints(
        IPortfolioRepository upperUnitRepository,
        IUnitReader unitReader,
        IConnectionReader connectionReader,
        IUnitStore unitStore,
        IUnitSettings unitSettings,
        IRbacAdministrationService rbacAdministrationService,
        IFeatureOrdering featureOrdering,
        IBlockedItemService blockedItemService,
        IUnitLifecycle unitLifecycle,
        ILighthouseClock clock,
        OwnerSettingRefusals ownerSettingRefusals,
        IDefaultSizeGuessStore defaultSizeGuessStore,
        IFeatureRepository featureRepository,
        IUpperUnitStartsOver upperUnitStartsOver,
        IUpperItemOutlookReader upperItemOutlooks)
        : ControllerBase
#pragma warning restore S107, S6960
    {
        [NonAction]
        public async Task<ActionResult<PortfolioDto>> Get(int unitId)
        {
            return await ReadUpperUnit(unitId, async upperUnit =>
            {
                var features = featureRepository.FeaturesOfUpperUnitWithoutTheirUpperUnits(upperUnit.Id);
                var leafUnitIds = (await upperItemOutlooks.LeafUnitsWorkingOnTheItemsOf(upperUnit, features)).ToArray();
                var readableLeafUnitIds = await rbacAdministrationService
                    .GetReadableTeamIdsAsync(User, leafUnitIds, HttpContext?.RequestAborted ?? default)
                    .ConfigureAwait(false);
                var readableLeafUnitIdSet = (readableLeafUnitIds ?? leafUnitIds)
                    .ToHashSet();

                var sizeGuess = await defaultSizeGuessStore.For(upperUnit, HttpContext?.RequestAborted ?? default);
                return new PortfolioDto(upperUnit, features, leafUnitIds, featureOrdering, unitReader.NamesOf(leafUnitIds), sizeGuess, readableLeafUnitIdSet);
            });
        }

        [NonAction]
        public Task<ActionResult> Refresh(int unitId, CancellationToken cancellationToken)
            => Refresh(UnitId.ForPortfolio(unitId), cancellationToken);

        [NonAction]
        public async Task<ActionResult> Refresh(UnitId unit, CancellationToken cancellationToken)
        {
            var refresh = await unitSettings.RequestRefresh(unit, cancellationToken);

            if (refresh is RefreshRequest.UnitNeedsItemTypes)
            {
                return this.NeedsItemTypes();
            }

            return Ok();
        }

        [NonAction]
        public Task<IActionResult> Delete(int unitId) => Delete(UnitId.ForPortfolio(unitId));

        [NonAction]
        public async Task<IActionResult> Delete(UnitId unit)
        {
            var cancellationToken = HttpContext?.RequestAborted ?? default;

            var outcome = await unitLifecycle.Delete(unit, cancellationToken);
            if (outcome is DeletionOutcome.UnitNotFound)
            {
                return NotFound();
            }

            return NoContent();
        }

        [NonAction]
        public async Task<ActionResult<PortfolioSettingDto>> Save(int unitId, PortfolioSettingDto upperUnitSetting)
        {
            var baselineValidation = BaselineValidationService.Validate(
                upperUnitSetting.ProcessBehaviourChartBaselineStartDate,
                upperUnitSetting.ProcessBehaviourChartBaselineEndDate,
                upperUnitSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            var storedUpperUnit = unitReader.UpperUnitOnItsConnection(connectionReader, unitId);
            if (PortfolioSettingsChecks.RefusalOf(this, ownerSettingRefusals, blockedItemService,
                    new PortfolioToCheck(storedUpperUnit, storedUpperUnit, storedUpperUnit?.Connection), upperUnitSetting, out var built) is { } refusal)
            {
                return refusal;
            }

            if (storedUpperUnit is null)
            {
                return NotFound();
            }

            await KeepOwningLeafUnitTheCallerCannotRead(storedUpperUnit.Portfolio, upperUnitSetting);

            var sizeGuess = await defaultSizeGuessStore.Stage(UnitId.ForPortfolio(unitId), upperUnitSetting.ToDefaultSizeGuess(), upperUnitSetting.ToGuessedSizeUpdate(), HttpContext?.RequestAborted ?? default);

            Portfolio? savedUpperUnit = null;
            var startsOver = false;
            var outcome = await unitSettings.SavePortfolio(unitId, upperUnit =>
            {
                startsOver = upperUnit.WorkItemRelatedSettingsChanged(upperUnitSetting);
                ApplyRequestedSettings(OnTheConnectionItIsStoredOn(upperUnit, storedUpperUnit.Connection), upperUnitSetting, built!);
                savedUpperUnit = upperUnit;
            }, HttpContext?.RequestAborted ?? default);

            // Only once the new settings are stored: a refused save keeps the items with the question it still asks.
            if (startsOver && outcome is UnitSaveOutcome.UnitSaved && savedUpperUnit is not null)
            {
                await upperUnitStartsOver.LetGoOfEveryItem(savedUpperUnit);
            }

            return await AnswerTo(outcome, savedUpperUnit, storedUpperUnit.Connection, sizeGuess);
        }

        private Task<IReadOnlyCollection<int>> LeafUnitIdsOf(Portfolio upperUnit)
            => upperItemOutlooks.LeafUnitsWorkingOnTheItemsOf(upperUnit, featureRepository.FeaturesOfUpperUnitWithoutTheirUpperUnits(upperUnit.Id));

        private async Task<PortfolioSettingDto> SettingDtoOf(PortfolioOnItsConnection upperUnit, DefaultSizeGuessValues sizeGuess)
        {
            var leafUnitIds = await LeafUnitIdsOf(upperUnit.Portfolio);
            return upperUnit.ToPortfolioSettingDto(sizeGuess, leafUnitIds, unitReader.NamesOf(leafUnitIds.ToArray()));
        }

        private void ApplyRequestedSettings(PortfolioOnItsConnection upperUnitOnItsConnection, PortfolioSettingDto upperUnitSetting, PortfolioSettingsBuilt built)
        {
            var upperUnit = upperUnitOnItsConnection.Portfolio;

            upperUnitOnItsConnection.SyncWithPortfolioSettings(upperUnitSetting, unitReader, built);
            upperUnit.BlockedRuleSetJson = upperUnitSetting.BlockedRuleSetJson;

            if (upperUnitSetting.ConcurrencyToken.HasValue)
            {
                unitStore.ApplyConcurrencyTokenForEdit(upperUnit, upperUnitSetting.ConcurrencyToken.Value);
            }
        }

        private async Task<ActionResult<PortfolioSettingDto>> AnswerTo(UnitSaveOutcome outcome, Portfolio? savedUpperUnit, WorkTrackingSystemConnection storedOn, DefaultSizeGuessValues sizeGuess) => outcome switch
        {
            UnitSaveOutcome.ItemTypeNotMapped refused => this.ItemTypeNotOnLevel(UnitRefusals.PortfolioItemTypeNotOnLevel, refused),
            UnitSaveOutcome.LevelNotFilledByConnection refused => this.LevelNotFilledByConnection(refused),
            UnitSaveOutcome.UnitSaved when savedUpperUnit is not null => Ok(await SettingDtoOf(OnTheConnectionItIsStoredOn(savedUpperUnit, storedOn), sizeGuess)),
            UnitSaveOutcome.ChangedMeanwhile => this.SavedByAnotherMeanwhile(),
            _ => NotFound(),
        };

        // The settings leave out an Owning Team the caller cannot read, so the form sends no owner back.
        // That must not read as "clear the owner", or any save by such a caller would wipe it. The stored owner
        // is read from its id: the loaded Portfolio only carries the Team itself when something else pulled it in.
        private async Task KeepOwningLeafUnitTheCallerCannotRead(Portfolio upperUnit, PortfolioSettingDto upperUnitSetting)
        {
            var storedOwnerId = upperUnit.OwningTeamId;
            if (upperUnitSetting.OwningTeam is not null || storedOwnerId is null)
            {
                return;
            }

            var readableLeafUnitIds = await rbacAdministrationService
                .GetReadableTeamIdsAsync(User, [storedOwnerId.Value], HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);

            if (!readableLeafUnitIds.Contains(storedOwnerId.Value))
            {
                var storedOwnerName = unitReader.FindTeam(storedOwnerId.Value)?.Name ?? string.Empty;
                upperUnitSetting.OwningTeam = new EntityReferenceDto(storedOwnerId.Value, storedOwnerName);
            }
        }

        // A save may move the Portfolio to another connection, which is then the one its settings are answered from.
        private PortfolioOnItsConnection OnTheConnectionItIsStoredOn(Portfolio upperUnit, WorkTrackingSystemConnection storedOn)
            => new(upperUnit, storedOn.Id == upperUnit.WorkTrackingSystemConnectionId
                ? storedOn
                : connectionReader.Find(upperUnit.WorkTrackingSystemConnectionId)!);

        [NonAction]
        public async Task<ActionResult<PortfolioSettingDto>> Settings(int unitId)
        {
            return await ReadUpperUnit(unitId, OnItsConnection, async upperUnitOnItsConnection =>
            {
                var upperUnit = upperUnitOnItsConnection.Portfolio;
                var leafUnitIds = await LeafUnitIdsOf(upperUnit);
                var relatedLeafUnitIds = leafUnitIds.AsEnumerable();
                if (upperUnit.OwningTeam is not null)
                {
                    relatedLeafUnitIds = relatedLeafUnitIds.Append(upperUnit.OwningTeam.Id);
                }

                var relatedLeafUnitIdArray = relatedLeafUnitIds.Distinct().ToArray();

                var readableLeafUnitIds = await rbacAdministrationService
                    .GetReadableTeamIdsAsync(User, relatedLeafUnitIdArray, HttpContext?.RequestAborted ?? default)
                    .ConfigureAwait(false);
                var readableLeafUnitIdSet = (readableLeafUnitIds ?? relatedLeafUnitIdArray)
                    .ToHashSet();

                var sizeGuess = await defaultSizeGuessStore.For(upperUnit, HttpContext?.RequestAborted ?? default);
                var upperUnitSettingDto = upperUnitOnItsConnection.ToPortfolioSettingDto(sizeGuess, leafUnitIds, unitReader.NamesOf(leafUnitIds.ToArray()), readableLeafUnitIdSet);
                upperUnitSettingDto.BlockedRuleSetJson = blockedItemService.GetEffectiveRuleSetJson(upperUnit, upperUnitOnItsConnection.Connection);
                return upperUnitSettingDto;
            });
        }

        [NonAction]
        public ActionResult<PortfolioSizeDto> Size(UnitId unit)
        {
            if (!unitReader.Exists(unit))
            {
                return NotFound();
            }

            return Ok(new PortfolioSizeDto(new PortfolioSize(upperUnitRepository.FeatureCountOf(unit.Number))));
        }

        // The Portfolio is read for its names and counts only, so no forecast comes with it.
        private Task<ActionResult<TResult>> ReadUpperUnit<TResult>(int unitId, Func<Portfolio, Task<TResult>> describe)
            => ReadUpperUnit(unitId, upperUnit => upperUnit, describe);

        private async Task<ActionResult<TResult>> ReadUpperUnit<TRead, TResult>(int unitId, Func<Portfolio, TRead?> read, Func<TRead, Task<TResult>> describe)
            where TRead : class
        {
            var upperUnit = upperUnitRepository.OneWithoutForecasts(unitId);
            if (upperUnit is null || read(upperUnit) is not { } found)
            {
                return NotFound();
            }

            return Ok(await describe(found));
        }

        private PortfolioOnItsConnection? OnItsConnection(Portfolio upperUnit)
            => connectionReader.Find(upperUnit.WorkTrackingSystemConnectionId) is { } connection ? new PortfolioOnItsConnection(upperUnit, connection) : null;
    }
}
