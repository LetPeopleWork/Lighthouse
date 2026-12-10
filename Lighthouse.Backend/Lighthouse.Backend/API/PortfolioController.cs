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
    [Route("api/v1/portfolios/{portfolioId:int}")]
    [Route("api/latest/portfolios/{portfolioId:int}")]
    [ApiController]
    // S107 (too many constructor parameters): two of them are single seams. Building an ordering comparer
    // anywhere else is how two screens end up sorting differently, and the Parent sources refusals must
    // read the same way for every Team and Portfolio save, so callers are handed each one rather than
    // allowed to construct their own.
#pragma warning disable S107
    public class PortfolioController(
        IPortfolioRepository portfolioRepository,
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
        IFeatureRepository featureRepository)
        : ControllerBase
#pragma warning restore S107
    {
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult<PortfolioDto>> Get(int portfolioId)
        {
            return await ReadPortfolio(portfolioId, async portfolio =>
            {
                var features = featureRepository.FeaturesOfPortfolioWithoutTheirPortfolios(portfolio.Id);
                var teamIds = Feature.LeafUnitIdsOf(features).ToArray();
                var readableTeamIds = await rbacAdministrationService
                    .GetReadableTeamIdsAsync(User, teamIds, HttpContext?.RequestAborted ?? default)
                    .ConfigureAwait(false);
                var readableTeamIdSet = (readableTeamIds ?? teamIds)
                    .ToHashSet();

                return new PortfolioDto(portfolio, features, featureOrdering, unitReader.NamesOf(teamIds), readableTeamIdSet);
            });
        }

        [HttpPost("refresh")]
        [LicenseGuard(CheckPortfolioConstraint = true)]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult> UpdateFeaturesForPortfolio(int portfolioId, CancellationToken cancellationToken)
        {
            var refresh = await unitSettings.RequestRefresh(UnitId.ForPortfolio(portfolioId), cancellationToken);

            if (refresh is RefreshRequest.UnitNeedsItemTypes)
            {
                return this.NeedsItemTypes();
            }

            return Ok();
        }

        [HttpDelete]
        [RbacGuard(RbacGuardRequirement.CanDeleteUnit)]
        public async Task<IActionResult> DeletePortfolio(int portfolioId)
        {
            var cancellationToken = HttpContext?.RequestAborted ?? default;

            var outcome = await unitLifecycle.Delete(UnitId.ForPortfolio(portfolioId), cancellationToken);
            if (outcome is DeletionOutcome.UnitNotFound)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpPut]
        [LicenseGuard(CheckPortfolioConstraint = true)]
        [RbacGuard(RbacGuardRequirement.PortfolioWrite, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult<PortfolioSettingDto>> UpdatePortfolio(int portfolioId, PortfolioSettingDto portfolioSetting)
        {
            var baselineValidation = BaselineValidationService.Validate(
                portfolioSetting.ProcessBehaviourChartBaselineStartDate,
                portfolioSetting.ProcessBehaviourChartBaselineEndDate,
                portfolioSetting.DoneItemsCutoffDays, clock.Today);

            if (!baselineValidation.IsValid)
            {
                return BadRequest(baselineValidation.ErrorMessage);
            }

            var storedPortfolio = unitReader.PortfolioOnItsConnection(connectionReader, portfolioId);
            var portfolioForValidation = storedPortfolio?.Portfolio;

            var stateMappingValidation = StateMappingValidator.ValidateSettings(portfolioSetting, portfolioForValidation);
            if (!stateMappingValidation.IsValid)
            {
                return BadRequest(stateMappingValidation.Errors);
            }

            if (!TeamController.IsStalenessThresholdInRange(portfolioSetting.StalenessThresholdDays))
            {
                return BadRequest($"Staleness threshold must be between {TeamController.MinStalenessThresholdDays} and {TeamController.MaxStalenessThresholdDays} days.");
            }

            if (!TeamController.IsStalenessThresholdInRange(portfolioSetting.BlockedStalenessThresholdDays))
            {
                return BadRequest($"Blocked staleness threshold must be between {TeamController.MinStalenessThresholdDays} and {TeamController.MaxStalenessThresholdDays} days.");
            }

            if (storedPortfolio != null)
            {
                var blockedError = RuleSetValidation.ValidateBlockedRuleSet(
                    portfolioSetting.BlockedRuleSetJson, storedPortfolio.Portfolio, storedPortfolio.Connection, blockedItemService);
                if (blockedError != null)
                {
                    return BadRequest(blockedError);
                }
            }

            if (ownerSettingRefusals.RefusalOf(this, SettingsOwnerKind.Portfolio, storedPortfolio, storedPortfolio?.Connection, portfolioSetting) is { } settingRefusal)
            {
                return settingRefusal;
            }

            if (storedPortfolio is null)
            {
                return NotFound();
            }

            await KeepOwningTeamTheCallerCannotRead(storedPortfolio.Portfolio, portfolioSetting);

            var sizeGuess = portfolioSetting.ToDefaultSizeGuess();
            await defaultSizeGuessStore.Stage(UnitId.ForPortfolio(portfolioId), sizeGuess, HttpContext?.RequestAborted ?? default);

            Portfolio? savedPortfolio = null;
            var outcome = await unitSettings.SavePortfolio(portfolioId, portfolio =>
            {
                ApplyRequestedSettings(OnTheConnectionItIsStoredOn(portfolio, storedPortfolio.Connection), portfolioSetting);
                savedPortfolio = portfolio;
            }, HttpContext?.RequestAborted ?? default);

            return AnswerTo(outcome, savedPortfolio, storedPortfolio.Connection, sizeGuess);
        }

        private IReadOnlyCollection<int> LeafUnitIdsOf(Portfolio portfolio) => Feature.LeafUnitIdsOf(featureRepository.FeaturesOfPortfolioWithoutTheirPortfolios(portfolio.Id));

        private PortfolioSettingDto SettingDtoOf(PortfolioOnItsConnection portfolio, DefaultSizeGuessValues sizeGuess)
        {
            var leafUnitIds = LeafUnitIdsOf(portfolio.Portfolio);
            return portfolio.ToPortfolioSettingDto(sizeGuess, leafUnitIds, unitReader.NamesOf(leafUnitIds.ToArray()));
        }

        private void ApplyRequestedSettings(PortfolioOnItsConnection portfolioOnItsConnection, PortfolioSettingDto portfolioSetting)
        {
            var portfolio = portfolioOnItsConnection.Portfolio;

            if (portfolio.WorkItemRelatedSettingsChanged(portfolioSetting))
            {
                // Drop this portfolio's claim on its Features rather than deleting them: another
                // portfolio may still hold the same Feature. The orphan cleanup deletes the ones
                // nobody claims any more.
                foreach (var held in featureRepository.EveryFeatureOfPortfolio(portfolio.Id))
                {
                    held.IsNoLongerHeldBy(portfolio);
                }
            }

            portfolioOnItsConnection.SyncWithPortfolioSettings(portfolioSetting, unitReader);
            portfolio.BlockedRuleSetJson = portfolioSetting.BlockedRuleSetJson;

            if (portfolioSetting.ConcurrencyToken.HasValue)
            {
                unitStore.ApplyConcurrencyTokenForEdit(portfolio, portfolioSetting.ConcurrencyToken.Value);
            }
        }

        private ActionResult<PortfolioSettingDto> AnswerTo(UnitSaveOutcome outcome, Portfolio? savedPortfolio, WorkTrackingSystemConnection storedOn, DefaultSizeGuessValues sizeGuess) => outcome switch
        {
            UnitSaveOutcome.ItemTypeNotMapped refused => this.ItemTypeNotOnLevel(UnitRefusals.PortfolioItemTypeNotOnLevel, refused),
            UnitSaveOutcome.UnitSaved when savedPortfolio is not null => Ok(SettingDtoOf(OnTheConnectionItIsStoredOn(savedPortfolio, storedOn), sizeGuess)),
            UnitSaveOutcome.ChangedMeanwhile => this.SavedByAnotherMeanwhile(),
            _ => NotFound(),
        };

        // The settings leave out an Owning Team the caller cannot read, so the form sends no owner back.
        // That must not read as "clear the owner", or any save by such a caller would wipe it. The stored owner
        // is read from its id: the loaded Portfolio only carries the Team itself when something else pulled it in.
        private async Task KeepOwningTeamTheCallerCannotRead(Portfolio portfolio, PortfolioSettingDto portfolioSetting)
        {
            var storedOwnerId = portfolio.OwningTeamId;
            if (portfolioSetting.OwningTeam is not null || storedOwnerId is null)
            {
                return;
            }

            var readableTeamIds = await rbacAdministrationService
                .GetReadableTeamIdsAsync(User, [storedOwnerId.Value], HttpContext?.RequestAborted ?? default)
                .ConfigureAwait(false);

            if (!readableTeamIds.Contains(storedOwnerId.Value))
            {
                var storedOwnerName = unitReader.FindTeam(storedOwnerId.Value)?.Name ?? string.Empty;
                portfolioSetting.OwningTeam = new EntityReferenceDto(storedOwnerId.Value, storedOwnerName);
            }
        }

        // A save may move the Portfolio to another connection, which is then the one its settings are answered from.
        private PortfolioOnItsConnection OnTheConnectionItIsStoredOn(Portfolio portfolio, WorkTrackingSystemConnection storedOn)
            => new(portfolio, storedOn.Id == portfolio.WorkTrackingSystemConnectionId
                ? storedOn
                : connectionReader.Find(portfolio.WorkTrackingSystemConnectionId)!);

        [HttpGet("settings")]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        public async Task<ActionResult<PortfolioSettingDto>> GetPortfolioSettings(int portfolioId)
        {
            return await ReadPortfolio(portfolioId, OnItsConnection, async portfolioOnItsConnection =>
            {
                var portfolio = portfolioOnItsConnection.Portfolio;
                var leafUnitIds = LeafUnitIdsOf(portfolio);
                var relatedTeamIds = leafUnitIds.AsEnumerable();
                if (portfolio.OwningTeam is not null)
                {
                    relatedTeamIds = relatedTeamIds.Append(portfolio.OwningTeam.Id);
                }

                var relatedTeamIdArray = relatedTeamIds.Distinct().ToArray();

                var readableTeamIds = await rbacAdministrationService
                    .GetReadableTeamIdsAsync(User, relatedTeamIdArray, HttpContext?.RequestAborted ?? default)
                    .ConfigureAwait(false);
                var readableTeamIdSet = (readableTeamIds ?? relatedTeamIdArray)
                    .ToHashSet();

                var sizeGuess = await defaultSizeGuessStore.For(UnitId.ForPortfolio(portfolio.Id), HttpContext?.RequestAborted ?? default);
                var portfolioSettingDto = portfolioOnItsConnection.ToPortfolioSettingDto(sizeGuess, leafUnitIds, unitReader.NamesOf(leafUnitIds.ToArray()), readableTeamIdSet);
                portfolioSettingDto.BlockedRuleSetJson = blockedItemService.GetEffectiveRuleSetJson(portfolio, portfolioOnItsConnection.Connection);
                return portfolioSettingDto;
            });
        }

        [HttpGet("size")]
        [RbacGuard(RbacGuardRequirement.PortfolioRead, ScopeIdRouteKey = "portfolioId")]
        public ActionResult<PortfolioSizeDto> GetPortfolioSize(int portfolioId)
        {
            if (!unitReader.Exists(UnitId.ForPortfolio(portfolioId)))
            {
                return NotFound();
            }

            return Ok(new PortfolioSizeDto(new PortfolioSize(portfolioRepository.FeatureCountOf(portfolioId))));
        }

        // The Portfolio is read for its names and counts only, so no forecast comes with it.
        private Task<ActionResult<TResult>> ReadPortfolio<TResult>(int portfolioId, Func<Portfolio, Task<TResult>> describe)
            => ReadPortfolio(portfolioId, portfolio => portfolio, describe);

        private async Task<ActionResult<TResult>> ReadPortfolio<TRead, TResult>(int portfolioId, Func<Portfolio, TRead?> read, Func<TRead, Task<TResult>> describe)
            where TRead : class
        {
            var portfolio = portfolioRepository.OneWithoutForecasts(portfolioId);
            if (portfolio is null || read(portfolio) is not { } found)
            {
                return NotFound();
            }

            return Ok(await describe(found));
        }

        private PortfolioOnItsConnection? OnItsConnection(Portfolio portfolio)
            => connectionReader.Find(portfolio.WorkTrackingSystemConnectionId) is { } connection ? new PortfolioOnItsConnection(portfolio, connection) : null;
    }
}
