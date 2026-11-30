namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>The freshness value of each level, keyed by the stored level key, such as Team or Portfolio.</summary>
    public interface ILevelFreshnessSettings
    {
        Task<IReadOnlyDictionary<string, int>> All(CancellationToken cancellationToken);

        /// <returns>Why the value was refused, or null when it was stored.</returns>
        Task<string?> Save(string level, int maxAgeMinutes, CancellationToken cancellationToken);
    }
}
