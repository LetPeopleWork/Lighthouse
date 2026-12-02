using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public interface ITerminologyStore
    {
        /// <returns>Every stored row, ordered by Id.</returns>
        IReadOnlyList<TerminologyEntry> AllById();

        /// <returns>The tracked row holding the key, so a change to it is written by the next save, or null when no row holds it.</returns>
        TerminologyEntry? FindByKey(string key);

        Task Save();
    }
}
