using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The four names a System Admin gives a level when renaming it, as typed: untrimmed and possibly empty.</summary>
    public sealed record LevelNames(string UnitSingular, string UnitPlural, string ItemSingular, string ItemPlural)
    {
        public TermPair UnitName => new(UnitSingular, UnitPlural);

        public TermPair ItemName => new(ItemSingular, ItemPlural);
    }
}
