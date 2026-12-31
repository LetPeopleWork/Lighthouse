using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [Authorize]
    public class FeaturesController : ControllerBase
    {
        private readonly IFeatureRepository featureRepository;
        private readonly IWorkItemRepository workItemRepository;
        private readonly IBlackoutPeriodService blackoutPeriodService;
        private readonly IRbacAdministrationService rbacAdministrationService;
        private readonly IBlockedItemService blockedItemService;
        private readonly IFeaturePositionMap featurePositionMap;
        private readonly IFeatureMoveAuthorization featureMoveAuthorization;
        private readonly IFeatureRankingService featureRankingService;
        private readonly IFeatureOrderingPolicyProvider featureOrderingPolicyProvider;
        private readonly ILighthouseClock clock;
        private readonly FeatureDependencyRendering dependencyRendering;
        private readonly IItemForecastReader itemForecasts;
        private readonly IUnitReader unitReader;
        private readonly IConnectionReader connectionReader;
        private readonly IUpperItemOutlookReader upperItemOutlooks;
        private readonly IOrganisationStructureQuery structureQuery;
        private readonly IFeatureWorkReader featureWork;
        private readonly UnitsOpenToReaderLookup unitsOpenToReader;

#pragma warning disable S107 // Every parameter is a distinct port this controller drives; bundling them into a parameter object would only hide the arity, not the coupling.
        public FeaturesController(
            IFeatureRepository featureRepository,
            IWorkItemRepository workItemRepository,
            IBlackoutPeriodService blackoutPeriodService,
            IRbacAdministrationService rbacAdministrationService,
            IBlockedItemService blockedItemService,
            IFeaturePositionMap featurePositionMap,
            IFeatureMoveAuthorization featureMoveAuthorization,
            IFeatureRankingService featureRankingService,
            IFeatureOrderingPolicyProvider featureOrderingPolicyProvider,
            ILighthouseClock clock,
            IDependencyDecision dependencyDecision,
            IItemForecastReader itemForecasts,
            IUnitReader unitReader,
            IConnectionReader connectionReader,
            IUpperItemOutlookReader upperItemOutlooks,
            IOrganisationStructureQuery structureQuery,
            IFeatureWorkReader featureWork,
            UnitsOpenToReaderLookup unitsOpenToReader)
#pragma warning restore S107
        {
            this.unitReader = unitReader;
            this.connectionReader = connectionReader;
            this.upperItemOutlooks = upperItemOutlooks;
            this.structureQuery = structureQuery;
            this.featureWork = featureWork;
            this.unitsOpenToReader = unitsOpenToReader;
            this.featureRepository = featureRepository;
            this.workItemRepository = workItemRepository;
            this.blackoutPeriodService = blackoutPeriodService;
            this.rbacAdministrationService = rbacAdministrationService;
            this.blockedItemService = blockedItemService;
            this.featurePositionMap = featurePositionMap;
            this.featureMoveAuthorization = featureMoveAuthorization;
            this.featureRankingService = featureRankingService;
            this.featureOrderingPolicyProvider = featureOrderingPolicyProvider;
            this.clock = clock;
            this.itemForecasts = itemForecasts;
            dependencyRendering = new FeatureDependencyRendering(featureRepository, rbacAdministrationService, dependencyDecision, itemForecasts);
        }

        /// <summary>
        /// Every Feature the caller may read, across every Portfolio, in the order the forecast draws from.
        /// Free on every instance - this is the list every screen reads, not the paid re-ordering page.
        /// </summary>
        [CheckedInHandler("Returns only the Features the caller may read and leaves out the rest.")]
        [HttpGet]
        public async Task<ActionResult<List<FeatureDto>>> GetAllFeatures()
        {
            var features = await FeatureDtosOf(featureRepository.GetAll().ToList(), everyFeatureIsLoaded: true);

            return Ok(features);
        }

        [CheckedInHandler("Returns only those of the named Features the caller may read and leaves out the rest.")]
        [HttpGet("ids")]
        public async Task<ActionResult<List<FeatureDto>>> GetFeatureDetailsById([FromQuery] List<int> featureIds)
        {
            if (featureIds.Count == 0)
            {
                return BadRequest();
            }

            var featureDetails = await FeatureDtosOf(featureRepository.FeaturesWithIds(featureIds));

            return Ok(featureDetails);
        }

        [CheckedInHandler("Returns only those of the named Features the caller may read and leaves out the rest.")]
        [HttpGet("references")]
        public async Task<ActionResult<List<FeatureDto>>> GetFeatureDetailsByReference([FromQuery] List<string> featureReferences)
        {
            if (featureReferences.Count == 0)
            {
                return BadRequest();
            }

            var featureDetails = await FeatureDtosOf(featureRepository.FeaturesWithReferenceIds(featureReferences));

            return Ok(featureDetails);
        }

        [CheckedInHandler("A Feature the caller may not read answers as if it did not exist; children the caller may not read are counted, never named.")]
        [HttpGet("{featureId:int}/workitems")]
        public async Task<ActionResult<ItemChildrenDto>> GetFeatureWorkItems(int featureId)
        {
            var feature = featureRepository.GetById(featureId);
            if (feature is null)
            {
                return NotFound();
            }

            if (!await TheCallerMayRead(feature))
            {
                return NotFound();
            }

            var structure = await StructureRead.Of(structureQuery, RequestAborted);
            var children = (await featureWork.ChildrenOf([feature.Id], structure))[feature.Id];
            var listsItems = children.Count > 0 || feature.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf);

            return Ok(listsItems ? await ChildrenTheCallerMayRead(children) : WorkItemsOfTeamsBelow(feature));
        }

        private ItemChildrenDto WorkItemsOfTeamsBelow(Feature feature)
        {
            var workItems = workItemRepository.ItemsWithParent(feature.ReferenceId).ToList();

            var teamsOnTheirConnection = TeamsOnTheirConnection(workItems);

            var items = workItems
                .Select(w => new WorkItemDto(w, clock, w.Team != null && blockedItemService.IsBlocked(w, w.Team))
                {
                    Estimate = w.Team != null && teamsOnTheirConnection.TryGetValue(w.TeamId, out var team) ? WorkItemEstimateDto.For(team, w) : null
                })
                .ToList();

            return new ItemChildrenDto(items, HiddenCount: 0);
        }

        private async Task<ItemChildrenDto> ChildrenTheCallerMayRead(IReadOnlyList<Feature> children)
        {
            var readableUpperUnitIdSet = await GetReadableUpperUnitIds(children.SelectMany(child => child.UpperUnits).Select(unit => unit.Id));
            var items = children
                .Where(child => IsReadableBy(child, readableUpperUnitIdSet))
                .Select(child => new WorkItemDto(child, clock, false))
                .ToList();

            return new ItemChildrenDto(items, children.Count - items.Count);
        }

        /// <summary>One read per distinct Team and one per distinct connection, however many items there are.</summary>
        private Dictionary<int, TeamOnItsConnection> TeamsOnTheirConnection(IEnumerable<WorkItem> items)
        {
            var teams = items
                .Where(item => item.Team != null)
                .Select(item => item.TeamId)
                .Distinct()
                .Select(unitReader.FindTeam)
                .OfType<Team>()
                .ToList();
            var connections = teams
                .Select(team => team.WorkTrackingSystemConnectionId)
                .Distinct()
                .Select(connectionReader.Find)
                .OfType<WorkTrackingSystemConnection>()
                .ToDictionary(connection => connection.Id);

            return teams
                .Where(team => connections.ContainsKey(team.WorkTrackingSystemConnectionId))
                .ToDictionary(team => team.Id, team => new TeamOnItsConnection(team, connections[team.WorkTrackingSystemConnectionId]));
        }

        /// <summary>
        /// Moves one Feature to the place another one holds. Every gesture in the UI — Top, Up, Down,
        /// Bottom, and "above/below a named Feature" — arrives here, because they differ only in which row
        /// the client names as the target.
        /// </summary>
        [CheckedInHandler("Needs write access to every Portfolio the Feature belongs to; a Feature or target the caller may not read answers as if it did not exist.")]
        [HttpPatch("{featureId:int}/rank")]
        [LicenseGuard(RequirePremium = true)]
        public async Task<ActionResult> MoveFeature(int featureId, [FromBody] JsonElement move)
        {
            if (!TryReadTheTarget(move, out var targetFeatureId, out var placeBefore))
            {
                return BadRequest();
            }

            var feature = featureRepository.GetById(featureId);
            if (feature is null)
            {
                return NotFound();
            }

            if (!await TheCallerMayRead(feature))
            {
                return NotFound();
            }

            // While the tracker owns the order, a place written here is one nobody reads. Accepting it would
            // leave the caller looking at an unmoved list with no way to tell why.
            if (featureOrderingPolicyProvider.GetPolicy() != FeatureOrderingPolicy.ManualOrder)
            {
                return Forbid();
            }

            var verdicts = await GetMoveVerdicts([feature]);
            if (!verdicts[feature.Id].CanMove)
            {
                return Forbid();
            }

            // Only now, so a caller refused the move gets the same answer whatever target they named.
            // An unknown target falls through: the ranking service answers it, with the same 404.
            var target = targetFeatureId is null ? null : featureRepository.GetById(targetFeatureId.Value);
            if (target is not null && !await TheCallerMayRead(target))
            {
                return NotFound();
            }

            var placement = await featureRankingService.PlaceAsync(featureId, targetFeatureId, placeBefore, RequestAborted);

            return placement == FeatureMovePlacement.Placed ? Ok() : NotFound();
        }

        /// <summary>
        /// The command carries exactly one target. <c>beforeFeatureId: null</c> is the end of the
        /// order; naming both, or neither, is not a move and is not guessed at.
        /// </summary>
        private static bool TryReadTheTarget(JsonElement move, out int? targetFeatureId, out bool placeBefore)
        {
            targetFeatureId = null;
            placeBefore = true;

            if (move.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var namesBefore = move.TryGetProperty("beforeFeatureId", out var before);
            var namesAfter = move.TryGetProperty("afterFeatureId", out var after);

            if (namesBefore == namesAfter)
            {
                return false;
            }

            var named = namesBefore ? before : after;
            placeBefore = namesBefore;

            if (namesBefore && named.ValueKind == JsonValueKind.Null)
            {
                return true;
            }

            if (named.ValueKind != JsonValueKind.Number || !named.TryGetInt32(out var id))
            {
                return false;
            }

            targetFeatureId = id;
            return true;
        }

        /// <param name="everyFeatureIsLoaded">
        /// True when the list holds every Feature there is, so the caller's own list can answer the dependency
        /// question without loading the Features a second time. It is an optimisation and nothing else:
        /// a request for a handful gets the same verdicts, worked out over the same whole graph.
        /// </param>
        private async Task<List<FeatureDto>> FeatureDtosOf(
            IReadOnlyList<Feature> features, bool everyFeatureIsLoaded = false)
        {
            var structure = await StructureRead.Of(structureQuery, RequestAborted);
            var upperFacts = await UpperItemFacts.OfTheUpperItemsAmong(features, upperItemOutlooks, structure);

            // An item above the Teams lists neither the units nor the Teams beneath it, so they are asked about with the rest.
            var openToReader = await unitsOpenToReader.For(
                User,
                features.SelectMany(f => f.UpperUnits).Select(p => p.Id).Concat(UpperItemFacts.UnitIdsBelowIn(upperFacts.Values)),
                Feature.LeafUnitIdsOf(features).Concat(UpperItemFacts.LeafUnitsWithoutForecastBelow(upperFacts.Values)),
                RequestAborted);
            var positions = await featurePositionMap.GetAsync(RequestAborted);
            var forecasts = await itemForecasts.ForecastsOf([.. features.Select(f => f.Id)], ForecastParts.CompletionAndStarts);
            var forecastWindowStart = clock.TodayAsUtcMidnight;
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

            var readableUpperUnitIds = openToReader.UpperUnitIds.ToHashSet();
            var readable = features.Where(f => IsReadableBy(f, readableUpperUnitIds)).ToList();
            var verdicts = await featureMoveAuthorization.GetVerdictsAsync(User, readable, readableUpperUnitIds, RequestAborted);
            var dependencies = await dependencyRendering.WhatTheseFeaturesWaitOn(User, features, positions, everyFeatureIsLoaded, RequestAborted);
            var readings = new FeatureDtoReadings(blackoutPeriods, openToReader, positions, dependencies);

            return readable
                .Select(f => BuildFeatureDto(f, forecasts[f.Id], verdicts[f.Id], readings, structure.LowestOf(f.LevelsOfItsUnits()), upperFacts.GetValueOrDefault(f.Id)))
                .ToList();
        }

        private FeatureDto BuildFeatureDto(
            Feature feature,
            ItemForecast forecast,
            FeatureMoveVerdict verdict,
            FeatureDtoReadings readings,
            LevelId? level,
            UpperItemFacts? upperItem)
        {
            var isBlocked = feature.UpperUnits.Any(p => blockedItemService.IsBlocked(feature, p));

            var dto = new FeatureDto(feature, forecast, clock, readings.BlackoutPeriods, isBlocked, null, readings.OpenToReader, upperItem: upperItem)
            {
                // Null only if the Feature was deleted between the row read and the position read.
                Position = readings.Positions.TryGetValue(feature.Id, out var position) ? position : null,
                Level = level?.ToNumber(),
                CanMove = verdict.CanMove,
                MoveBlockReason = verdict.BlockReason,
            };

            dto.DependsOn.AddRange(readings.Dependencies.Of(feature));
            dto.BlockingPortfolios.AddRange(verdict.BlockingPortfolios.Select(p => new EntityReferenceDto(p.Id, p.Name)));

            return dto;
        }

        private async Task<IReadOnlyDictionary<int, FeatureMoveVerdict>> GetMoveVerdicts(IReadOnlyCollection<Feature> features)
        {
            var readableUpperUnitIdSet = await GetReadableUpperUnitIds(features.SelectMany(f => f.UpperUnits).Select(p => p.Id));

            return await featureMoveAuthorization.GetVerdictsAsync(User, features, readableUpperUnitIdSet, RequestAborted);
        }

        private async Task<bool> TheCallerMayRead(Feature feature)
        {
            var readableUpperUnitIdSet = await GetReadableUpperUnitIds(feature.UpperUnits.Select(p => p.Id));

            return IsReadableBy(feature, readableUpperUnitIdSet);
        }

        private static bool IsReadableBy(Feature feature, HashSet<int> readableUpperUnitIds)
            => FeatureReadability.IsReadableBy(feature, readableUpperUnitIds);

        private async Task<HashSet<int>> GetReadableUpperUnitIds(IEnumerable<int> upperUnitIds)
            => [.. await rbacAdministrationService.GetReadableUpperUnitIdsAsync(User, [.. upperUnitIds.Distinct()], RequestAborted)];

        private CancellationToken RequestAborted => HttpContext?.RequestAborted ?? default;
    }
}
