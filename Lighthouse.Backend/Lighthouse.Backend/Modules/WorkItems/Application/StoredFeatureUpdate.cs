using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class StoredFeatureUpdate(
        ILogger<StoredFeatureUpdate> logger,
        IFeatureRepository featureRepository,
        IDependencyReconciler dependencyReconciler)
    {
        public Feature AddOrUpdateFeature(Feature feature, Feature? featureFromDatabase)
        {
            var referencesFromTracker = feature.DependsOnReferences.ToList();
            var storedFeature = TheStoredFeatureFor(feature, featureFromDatabase);

            // On both branches: a Feature seen for the first time carries the links somebody drew on it
            // just as one already on file does. Reconciling only where a row already existed would leave
            // a new Feature waiting on nothing until the refresh after next, which looks like the tracker
            // simply had no links yet rather than like a bug.
            dependencyReconciler.Reconcile(storedFeature, referencesFromTracker);

            return storedFeature;
        }

        private Feature TheStoredFeatureFor(Feature feature, Feature? featureFromDatabase)
        {
            if (featureFromDatabase == null)
            {
                featureRepository.Add(feature);
                logger.LogDebug("Found New Feature {FeatureName}", feature.Name);
                return feature;
            }

            featureFromDatabase.Update(feature);
            logger.LogDebug("Updated Existing Feature {FeatureName}", feature.Name);
            return featureFromDatabase;
        }
    }
}
