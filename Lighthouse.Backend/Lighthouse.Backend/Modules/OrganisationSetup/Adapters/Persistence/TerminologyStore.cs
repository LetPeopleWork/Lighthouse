using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class TerminologyStore(LighthouseAppContext context) : ITerminologyStore
    {
        public IReadOnlyList<TerminologyEntry> AllById()
            => [.. context.TerminologyEntries.OrderBy(entry => entry.Id)];

        public TerminologyEntry? FindByKey(string key)
            => context.TerminologyEntries.SingleOrDefault(entry => entry.Key == key);

        public async Task Save()
        {
            await context.SaveChangesAsync();
        }
    }
}
