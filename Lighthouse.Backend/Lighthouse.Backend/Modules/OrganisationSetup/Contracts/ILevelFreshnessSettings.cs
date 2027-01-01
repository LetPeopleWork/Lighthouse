using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>The freshness value of each level, keyed by the stored level key, such as Team or Portfolio.</summary>
    public interface ILevelFreshnessSettings
    {
        Task<IReadOnlyDictionary<LevelId, int>> All(CancellationToken cancellationToken);

        Task<FreshnessSaveOutcome> Save(LevelId level, int maxAgeMinutes, CancellationToken cancellationToken);
    }
}
