using System.Security.Claims;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;

namespace Lighthouse.Backend.Services.Implementation
{
    public class FeatureListService(
        IFeatureListReader reader,
        IRbacAdministrationService rbacAdministrationService,
        IFeaturePositionMap featurePositionMap,
        IFeatureMoveAuthorization featureMoveAuthorization,
        FeatureDependencyRendering dependencyRendering,
        FeatureListActiveWork activeWork,
        FeatureListOwners owners) : IFeatureListService
    {
        public bool LeafUnitExists(int leafUnitId) => owners.LeafUnitExists(leafUnitId);

        public async Task<FeatureListRead> ForUpperUnitAsync(ClaimsPrincipal user, int upperUnitId, CancellationToken cancellationToken)
        {
            var heldElsewhere = await HeldElsewhere(user, upperUnitId, cancellationToken);
            return await ListOf(user, reader.FeaturesOfUpperUnit(upperUnitId), heldElsewhere, upperUnitId, cancellationToken);
        }

        public async Task<FeatureListRead> ForLeafUnitAsync(ClaimsPrincipal user, int leafUnitId, CancellationToken cancellationToken)
        {
            return await ListOf(user, reader.FeaturesOfLeafUnit(leafUnitId), [], null, cancellationToken);
        }

        private async Task<FeatureListRead> ListOf(ClaimsPrincipal user, IReadOnlyList<Feature> held, IReadOnlyList<ItemHeldElsewhere> heldElsewhere, int? upperUnitId, CancellationToken cancellationToken)
        {
            var readableUpperUnitIds = await ReadableUpperUnitIds(user, held.SelectMany(feature => feature.UpperUnits).Select(upperUnit => upperUnit.Id), cancellationToken);
            var readable = held.Where(feature => FeatureReadability.IsReadableBy(feature, readableUpperUnitIds)).ToList();

            var positions = await featurePositionMap.GetAsync(cancellationToken);
            var verdicts = await featureMoveAuthorization.GetVerdictsAsync(user, readable, readableUpperUnitIds, cancellationToken);
            var dependencies = await dependencyRendering.WhatTheseFeaturesWaitOn(user, readable, positions, everyFeatureIsLoaded: false, cancellationToken);
            var parents = await ParentsOf(user, readable, cancellationToken);
            var atWork = await activeWork.Of(user, readable, cancellationToken);

            var withoutParent = upperUnitId is { } unitId ? await ItemsWithoutParent(unitId, readable, cancellationToken) : null;

            return new FeatureListRead(readable, readableUpperUnitIds, positions, verdicts, dependencies, parents, atWork.Teams, heldElsewhere,
                teamIds => ReadableTeamIds(user, teamIds, cancellationToken), withoutParent,
                unitIds => ReadableUpperUnitIds(user, unitIds, cancellationToken), atWork.ActiveThroughUnreadableTeams);
        }

        /// <summary>How many of the items have no parent held on the next level up, or nothing when the unit has no level above or is not held.</summary>
        private async Task<int?> ItemsWithoutParent(int upperUnitId, IReadOnlyCollection<Feature> items, CancellationToken cancellationToken)
        {
            if (await owners.LevelAboveUnit(upperUnitId, cancellationToken) is not LevelAboveUnit.Level above)
            {
                return null;
            }

            var references = items.Select(item => item.ParentReferenceId).Where(reference => reference.Length > 0).Distinct(StringComparer.Ordinal).ToList();
            var held = await reader.ReferencesHeldOn(above.Id, references, cancellationToken);

            return items.Count(item => !item.HasParentIn(held));
        }

        /// <summary>The items this upper unit's query returns that another unit holds. A holder the reader may not read is never named.</summary>
        private async Task<List<ItemHeldElsewhere>> HeldElsewhere(ClaimsPrincipal user, int upperUnitId, CancellationToken cancellationToken)
        {
            var claims = reader.ClaimedButHeldElsewhere(upperUnitId);
            var readableHolders = await ReadableUpperUnitIds(user, claims.Values, cancellationToken);

            return [.. claims
                .OrderBy(claim => claim.Key, StringComparer.Ordinal)
                .Select(claim => new ItemHeldElsewhere(claim.Key, readableHolders.Contains(claim.Value) ? owners.UpperUnitName(claim.Value) : null))];
        }

        private async Task<List<FeatureParent>> ParentsOf(ClaimsPrincipal user, IReadOnlyCollection<Feature> features, CancellationToken cancellationToken)
        {
            var references = features
                .Select(feature => feature.ParentReferenceId)
                .Where(reference => !string.IsNullOrEmpty(reference))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var parents = reader.ParentsOf(references);
            var readableUpperUnitIds = await ReadableUpperUnitIds(user, parents.SelectMany(parent => parent.PortfolioIds), cancellationToken);

            // A parent in no Portfolio is visible to everyone, as a Feature in none is.
            return [.. parents
                .Where(parent => parent.PortfolioIds.Count == 0 || parent.PortfolioIds.Any(readableUpperUnitIds.Contains))
                .DistinctBy(parent => parent.ReferenceId, StringComparer.Ordinal)];
        }

        private async Task<HashSet<int>> ReadableUpperUnitIds(ClaimsPrincipal user, IEnumerable<int> upperUnitIds, CancellationToken cancellationToken)
        {
            var requested = upperUnitIds.Distinct().ToArray();
            var readable = await rbacAdministrationService.GetReadableUpperUnitIdsAsync(user, requested, cancellationToken).ConfigureAwait(false);

            return readable is { } ? readable.ToHashSet() : requested.ToHashSet();
        }

        private async Task<HashSet<int>> ReadableTeamIds(ClaimsPrincipal user, IEnumerable<int> teamIds, CancellationToken cancellationToken)
            => [.. await rbacAdministrationService.GetReadableTeamIdsAsync(user, [.. teamIds.Distinct()], cancellationToken)];
    }
}
