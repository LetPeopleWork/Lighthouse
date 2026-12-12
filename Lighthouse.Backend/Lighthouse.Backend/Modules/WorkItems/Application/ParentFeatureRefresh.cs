using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class ParentFeatureRefresh(
        ILogger<ParentFeatureRefresh> logger,
        IFeatureRepository featureRepository,
        FeatureDownload featureDownload,
        StoredFeatureUpdate storedFeatureUpdate)
    {
        private PortfolioFeatures HeldBy(Portfolio portfolio)
            => new(portfolio, featureRepository.EveryFeatureOfPortfolio(portfolio.Id), false);

        /// <summary>
        /// A Portfolio Feature can also be the issue above another of its Features. When the Feature half has
        /// already downloaded it in this refresh, the sweep does not ask for it again: a second reading would
        /// place it a second time, against the Features this refresh has just stored, and could save another
        /// parent over the one the Portfolio's counted line names.
        /// </summary>
        public async Task RefreshParentFeatures(PortfolioOnItsConnection project, bool fetchShapeChanged, HashSet<string> downloadedByTheFeatureHalf)
        {
            var workItemService = featureDownload.GetWorkItemServiceForWorkTrackingSystem(project.Connection.WorkTrackingSystem);
            var parentFeatureIds = HeldBy(project.Portfolio).All
                .Where(f => !string.IsNullOrEmpty(f.ParentReferenceId))
                .Select(f => f.ParentReferenceId)
                .Distinct()
                .Where(parentFeatureId => !downloadedByTheFeatureHalf.Contains(parentFeatureId))
                .ToList();

            if (parentFeatureIds.Count == 0)
            {
                logger.LogDebug("No Parent Features found for Project {ProjectName}", project.Portfolio.Name);
                return;
            }

            var parentFeatures = await featureDownload.ResolveRemoteParentFeatureFetch(workItemService, project, parentFeatureIds, TheStoredParentFeatures(parentFeatureIds), fetchShapeChanged);

            foreach (var parentFeature in parentFeatures)
            {
                parentFeature.IsParentFeature = true;

                var existingParentFeature = featureRepository.FeatureWithReferenceId(parentFeature.ReferenceId);
                storedFeatureUpdate.AddOrUpdateFeature(parentFeature, existingParentFeature);
            }

            await featureRepository.Save();
        }

        private List<Feature> TheStoredParentFeatures(List<string> parentFeatureIds)
        {
            var storedParentFeatures = new List<Feature>();

            foreach (var parentFeatureId in parentFeatureIds)
            {
                var stored = featureRepository.FeatureWithReferenceId(parentFeatureId);

                if (stored != null)
                {
                    storedParentFeatures.Add(stored);
                }
            }

            return storedParentFeatures;
        }
    }
}
