using System.Runtime.CompilerServices;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>A Delivery keeps only the ids of its Features. This keeps the Features beside it, for a test that reads its numbers without a database.</summary>
    public static class FeaturesHeldByADelivery
    {
        private static readonly ConditionalWeakTable<Delivery, List<Feature>> FeaturesByDelivery = new();

        /// <summary>Replaces the Features of the Delivery and remembers them. Each needs an id of its own, as it has once stored.</summary>
        public static void Hold(this Delivery delivery, params IEnumerable<Feature> features)
        {
            var held = features.ToList();
            if (held.Exists(feature => feature.Id == 0) || held.DistinctBy(feature => feature.Id).Count() != held.Count)
            {
                throw new ArgumentException($"The Features have the ids {string.Join(", ", held.Select(feature => feature.Id))}. A Delivery tells them apart by id: give each an id of its own, other than 0.", nameof(features));
            }

            delivery.ReplaceFeatures(held.Select(feature => feature.Id));
            FeaturesByDelivery.AddOrUpdate(delivery, held);
        }

        public static IReadOnlyList<Feature> FeaturesItHolds(this Delivery delivery)
        {
            var remembered = FeaturesByDelivery.TryGetValue(delivery, out var held) ? held : [];
            var unknown = delivery.FeatureIds.Except(remembered.Select(feature => feature.Id)).ToList();
            if (unknown.Count > 0)
            {
                throw new InvalidOperationException($"Delivery \"{delivery.Name}\" holds the Features {string.Join(", ", unknown)}, which the test did not put in with Hold. Put them in with Hold, so that their work and forecasts are found.");
            }

            return [.. remembered.Where(feature => delivery.FeatureIds.Contains(feature.Id))];
        }
    }
}
