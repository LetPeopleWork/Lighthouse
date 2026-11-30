using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public abstract record UnitSaveOutcome
    {
        private UnitSaveOutcome()
        {
        }

        public sealed record UnitSaved(UnitId Unit) : UnitSaveOutcome;

        /// <summary>The save names an item type the unit's connection does not map to the unit's level; nothing was saved.</summary>
        public sealed record ItemTypeNotMapped(string Type, string LevelName, string ConnectionName) : UnitSaveOutcome;

        public sealed record UnitToSaveNotFound(UnitId Unit) : UnitSaveOutcome;
    }
}
