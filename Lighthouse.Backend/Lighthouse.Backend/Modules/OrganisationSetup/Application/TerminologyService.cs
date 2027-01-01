using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    /// <summary>
    /// Terminology, with the eight words that name the levels answered from the levels once the upgrade has built
    /// them. Those words are changed by renaming a level, which also writes their rows, so a previous release rolled
    /// back to shows the same words; here they are refused.
    /// </summary>
    /// <remarks>
    /// The structure store is optional only because some compositions register Terminology without the levels; there,
    /// and before the upgrade has built the levels, the eight words are Terminology's own rows, as before the upgrade.
    /// </remarks>
    public class TerminologyService(ITerminologyStore store, SetUpLicence license, IOrganisationStructureStore? structureStore = null) : ITerminologyService
    {
        public IEnumerable<TerminologyEntry> GetAll()
        {
            var entries = store.AllById();
            var structure = LoadTheStructure();
            var words = structure is null ? null : TerminologyWords.Of(structure);

            return [.. entries.Select(entry => TerminologyWords.NamesALevel(entry.Key) ? AnsweredFrom(entry, words) : entry)];
        }

        public async Task<TerminologyUpdateOutcome> UpdateTerminology(IEnumerable<TerminologyEntry> terminology)
        {
            if (!license.CoversPremiumChanges())
            {
                return new TerminologyUpdateOutcome.NotPremium();
            }

            var entries = terminology.ToList();
            var structure = structureStore is null ? null : await structureStore.Load(CancellationToken.None);
            var keysNamingALevel = structure is null ? [] : entries.Select(entry => entry.Key).Where(TerminologyWords.NamesALevel).ToList();
            if (keysNamingALevel.Count > 0)
            {
                return new TerminologyUpdateOutcome.KeysNameALevel(keysNamingALevel);
            }

            foreach (var entry in entries)
            {
                // An entry with an unknown key is ignored: Terminology holds the words its seeder wrote, and no others.
                var existing = store.FindByKey(entry.Key);
                existing?.Value = entry.Value;
            }

            await store.Save();
            return new TerminologyUpdateOutcome.Updated();
        }

        // GetAll is synchronous on its port; the read is one small query on the request's own context.
        private OrganisationStructure? LoadTheStructure()
            => structureStore?.Load(CancellationToken.None).GetAwaiter().GetResult();

        // The level holds the word in use, also where the row was left empty or holds another word, so a rename of
        // the level shows. A removed level holds no word, and its rows are answered as they are stored.
        private static TerminologyEntry AnsweredFrom(TerminologyEntry entry, TerminologyWords? words) => new()
        {
            Id = entry.Id,
            Key = entry.Key,
            Description = entry.Description,
            DefaultValue = entry.DefaultValue,
            Value = words?.WordFor(entry.Key) is { } word ? entry.ValueRendering(word) : entry.Value,
            NamesALevel = true,
        };
    }
}
