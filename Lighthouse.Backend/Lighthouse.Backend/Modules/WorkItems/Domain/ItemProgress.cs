using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Domain
{
    /// <summary>How many of the items one level below an item are done, out of how many there are.</summary>
    public readonly record struct ItemProgress(int Done, int Total)
    {
        /// <summary>The progress of a Feature read from the Work Items its Teams hold for it.</summary>
        public static ItemProgress OfWorkItemsOf(Feature feature)
        {
            var total = feature.FeatureWork.Sum(work => work.TotalWorkItems);
            var remaining = feature.FeatureWork.Sum(work => work.RemainingWorkItems);

            return new ItemProgress(total - remaining, total);
        }
    }
}
