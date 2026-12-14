using Lighthouse.Backend.Extensions;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class RemainingWorkRefresh(
        ILogger<RemainingWorkRefresh> logger,
        IFeatureRepository featureRepository,
        IWorkItemRepository workItemRepository,
        IUnitReader unitReader,
        DefaultFeatureSize defaultFeatureSize,
        IOrganisationStructureQuery? structureQuery = null)
    {
        public Task UpdateRemainingWorkOfUpperUnit(Portfolio upperUnit, Lazy<PortfolioOnItsConnection?> upperUnitOnItsConnection)
            => UpdateRemainingWork(upperUnit, upperUnitOnItsConnection, () => featureRepository.EveryFeatureOfPortfolio(upperUnit.Id));

        /// <summary>For a refresh of the upper unit itself, which has just read the Features it holds and hands them on.</summary>
        public Task UpdateRemainingWorkOfUpperUnit(Portfolio upperUnit, Lazy<PortfolioOnItsConnection?> upperUnitOnItsConnection, IReadOnlyList<Feature> held)
            => UpdateRemainingWork(upperUnit, upperUnitOnItsConnection, () => held);

        // Only the items right above the leaf units hold the work of each leaf unit, so the items of an upper unit on
        // another place are left with none, which also clears work a refresh wrote while a level was being added.
        private async Task LeaveNoWorkOfLeafUnits(IReadOnlyList<Feature> held)
        {
            foreach (var item in held)
            {
                item.DropWorkOfEveryLeafUnit();
            }

            await featureRepository.Save();
        }

        // Built without the structure, or before the levels are built, every upper unit sits right above the leaf
        // units, as it did while there were two levels at most.
        private async Task<bool> IsRightAboveTheLeafUnits(Portfolio upperUnit)
        {
            if (structureQuery is null || await structureQuery.Structure(CancellationToken.None) is not StructureRead.Migrated migrated)
            {
                return true;
            }

            var level = LevelId.Of(upperUnit);
            return migrated.Structure.Levels.FirstOrDefault(held => held.Level == level) is not { } placed || placed.Position.IsRightAboveTheLeaf;
        }

        private async Task UpdateRemainingWork(Portfolio upperUnit, Lazy<PortfolioOnItsConnection?> upperUnitOnItsConnection, Func<IReadOnlyList<Feature>> heldFeatures)
        {
            if (!await IsRightAboveTheLeafUnits(upperUnit))
            {
                await LeaveNoWorkOfLeafUnits(heldFeatures());
                return;
            }

            // Stryker disable once all: entry trace of the remaining-work pass; the pass itself is the statements below, which Stryker mutates on their own.
            logger.LogDebug("Updating Remaining Work for Portfolio {PortfolioName}", upperUnit.Name);
            await defaultFeatureSize.Load(upperUnit);

            var held = new PortfolioFeatures(upperUnit, heldFeatures(), defaultFeatureSize.InfersDefaultFeatureSize(upperUnit));

            RefreshRemainingWork(held);

            ExtrapolateNotBrokenDownFeatures(upperUnit, upperUnitOnItsConnection, held);

            await featureRepository.Save();

            // Stryker disable once all: exit trace of that same pass; nothing branches on it and no caller reads it.
            logger.LogDebug("Done Updating Remaining Work for Portfolio {PortfolioName}", upperUnit.Name);
        }

        private void RefreshRemainingWork(PortfolioFeatures portfolioFeatures)
        {
            var held = portfolioFeatures.All;
            foreach (var feature in held)
            {
                feature.ClearFeatureWork();
                feature.IsUsingDefaultFeatureSize = false;

                var allWorkForFeature = workItemRepository.ItemsWithParent(feature.ReferenceId);

                var teamsWithWork = allWorkForFeature
                    .Where(w => w.Team != null)
                    .Select(w => w.Team)
                    .DistinctBy(t => t.Id)
                    .ToList();

                foreach (var team in teamsWithWork)
                {
                    var totalWorkForFeatureForTeam = allWorkForFeature.Where(f => f.TeamId == team.Id).ToList();
                    var remainingWorkForFeatureForTeam = totalWorkForFeatureForTeam.Where(x => x.StateCategory != StateCategories.Done).ToList();

                    feature.AddOrUpdateWorkForTeam(team, remainingWorkForFeatureForTeam.Count, totalWorkForFeatureForTeam.Count);
                }
            }

            foreach (var feature in held)
            {
                feature.FeatureWork.RemoveAll(f => f.TotalWorkItems == 0);
            }
        }

        private void ExtrapolateNotBrokenDownFeatures(Portfolio portfolio, Lazy<PortfolioOnItsConnection?> portfolioOnItsConnection, PortfolioFeatures held)
        {
            var allTeams = new Lazy<IReadOnlyList<Team>>(() => [.. unitReader.AllTeams()]);

            foreach (var feature in held.ToOverrideWithDefaultSize(defaultFeatureSize.OverrideRealChildCountStates(portfolio)))
            {
                var actualTotal = feature.FeatureWork.Sum(x => x.TotalWorkItems);
                var defaultSize = defaultFeatureSize.GetDefaultRemainingWork(portfolio);

                if (actualTotal < defaultSize)
                {
                    feature.ClearFeatureWork();
                }
            }

            // Stryker disable once all: per-record narration. Its control asserts the set is present at Debug by fragment, so emptying one line deliberately leaves the others.
            logger.LogDebug("Extrapolating Not Broken Down Features for Portfolio {PortfolioName}", portfolio.Name);

            foreach (var feature in held.ToExtrapolate())
            {
                // Its connection was deleted while this refresh ran, and the Portfolio goes with it.
                if (portfolioOnItsConnection.Value is not { } onItsConnection)
                {
                    return;
                }

                // Stryker disable once all: same set — the extrapolation decision it narrates is the assignment below, whose own mutant is killed.
                logger.LogDebug("Feature {FeatureName} has no Work - Extrapolating", feature.Name);
                feature.IsUsingDefaultFeatureSize = true;

                var remainingWork = defaultFeatureSize.GetExtrapolatedRemainingWork(portfolio, feature);

                AssignExtrapolatedWorkToTeams(onItsConnection, feature, remainingWork, held, allTeams);

                // Stryker disable once all: same set — the work it reports was assigned by AssignExtrapolatedWorkToTeams above, whose mutants are killed.
                logger.LogDebug("Added {RemainingWork} Items to Feature {FeatureName}", remainingWork, feature.Name);
            }
        }

        private void AssignExtrapolatedWorkToTeams(PortfolioOnItsConnection portfolio, Feature feature, int remainingWork, PortfolioFeatures held, Lazy<IReadOnlyList<Team>> allTeams)
        {
            if (remainingWork <= 0)
            {
                return;
            }

            var involvedTeams = held.LeafUnitIds
                .Select(id => allTeams.Value.FirstOrDefault(team => team.Id == id))
                .OfType<Team>()
                .ToList();

            var owningTeams = involvedTeams.Count > 0
                ? involvedTeams
                : allTeams.Value.ToList();

            if (portfolio.Portfolio.OwningTeam != null)
            {
                // Stryker disable once all: trace of the owning-team branch; the null guard it sits under is mutated on its own and killed.
                logger.LogDebug("Owning Team for Portfolio is {TeamName} - using this for Default Work Assignment", portfolio.Portfolio.OwningTeam.Name);
                owningTeams = [portfolio.Portfolio.OwningTeam];
            }

            var featureOwnerValue =
                feature.GetAdditionalFieldValue(portfolio.FeatureOwnerAdditionalFieldDefinitionId);

            if (!string.IsNullOrEmpty(featureOwnerValue))
            {
                // Stryker disable once all: trace of the feature-owner branch; the IsNullOrEmpty guard it sits under is mutated on its own and killed.
                logger.LogDebug("Feature Owner Field for Project is configured - Getting value for Feature {FeatureName}: {OwnerValue}", feature.Name, featureOwnerValue);

                var featureOwners = allTeams.Value.Where(t => featureOwnerValue.Contains(t.Name)).ToList();

                // Stryker disable once all: covers the join separator too — the joined string is built for this message and read nowhere else.
                logger.LogDebug("Found following teams defined in Feature Owner field: {Owners}", string.Join(",", featureOwners.Select(t => t.Name)));
                if (featureOwners.Count > 0)
                {
                    owningTeams = featureOwners;
                }
            }

            var numberOfTeams = owningTeams.Count;
            if (numberOfTeams == 0)
            {
                logger.LogWarning("No teams available for extrapolation of feature {FeatureName} in portfolio {PortfolioName}", feature.Name, portfolio.Portfolio.Name);
                return;
            }

            var buckets = SplitIntoBuckets(remainingWork, numberOfTeams);
            for (var index = 0; index < numberOfTeams; index++)
            {
                var team = owningTeams[index];
                var totalWork = buckets[index];
                feature.AddOrUpdateWorkForTeam(team, totalWork, totalWork);

                // Stryker disable once all: narrates the AddOrUpdateWorkForTeam call above, whose removal is killed.
                logger.LogDebug("Added {TotalWork} Items for Feature {FeatureName} to Team {TeamName}", totalWork, feature.Name, team.Name);
            }
        }

        private static int[] SplitIntoBuckets(int itemCount, int numBuckets)
        {
            var buckets = new int[numBuckets];
            int quotient = itemCount / numBuckets;
            int remainder = itemCount % numBuckets;

            for (int i = 0; i < numBuckets; i++)
            {
                buckets[i] = quotient;
            }

            for (int i = 0; i < remainder; i++)
            {
                buckets[i]++;
            }

            return buckets;
        }
    }
}
