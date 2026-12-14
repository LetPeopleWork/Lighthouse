using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>
    /// The Terminology rows that name the levels. A level write keeps them in step with the level, so a previous
    /// release rolled back to, which reads only the rows, shows the same words.
    /// </summary>
    public sealed class LevelTerminologyRows(ITerminologyRows rows)
    {
        /// <summary>Writes the four rows of the level as the structure names it; the next structure save commits them.</summary>
        public void Follow(OrganisationStructure structure, LevelId level)
        {
            if (!TerminologyWords.HasRowsFor(level))
            {
                return;
            }

            var words = TerminologyWords.Of(structure);
            foreach (var key in TerminologyWords.KeysOf(level))
            {
                var row = rows.FindByKey(key);
                if (row is not null && words.WordFor(key) is { } word)
                {
                    row.Value = row.ValueRendering(word);
                }
            }
        }

        public LevelNames SeededLevelAbove() => TerminologyWords.SeededLevelAbove(rows.AllById());
    }
}
