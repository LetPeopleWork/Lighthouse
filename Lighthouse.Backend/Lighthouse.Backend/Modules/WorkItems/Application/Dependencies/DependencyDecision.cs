using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;

namespace Lighthouse.Backend.Modules.WorkItems.Application.Dependencies
{
    /// <summary>
    /// Reads the instance's licence and asks the one decision. Nothing else in this product reads the
    /// licence to work out what a dependency does: a screen that read it for itself and a forecast that read
    /// it for itself would be two answers to one question, and the day they differ a reader is told a
    /// purchase would move a date that would not move.
    /// </summary>
    public class DependencyDecision(
        IDependencyHonourPolicy dependencyHonourPolicy,
        ILicenseService licenseService) : IDependencyDecision
    {
        public HonouredDependencies About(
            IReadOnlyCollection<Feature> features,
            IReadOnlyDictionary<int, int>? placeOfEachFeature = null)
        {
            var facts = DependencyFacts.About(features, licenseService.CanUsePremiumFeatures(), placeOfEachFeature);

            return dependencyHonourPolicy.Evaluate(facts);
        }

        public HonouredDependencies About(
            IReadOnlyCollection<Feature> features,
            IReadOnlyDictionary<int, ItemForecast> forecasts)
            => dependencyHonourPolicy.Evaluate(DependencyFacts.About(features, forecasts, licenseService.CanUsePremiumFeatures()));
    }
}
