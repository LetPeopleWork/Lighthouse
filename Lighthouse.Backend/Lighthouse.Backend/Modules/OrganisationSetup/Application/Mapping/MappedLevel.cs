using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="UnitCount">How many units of this level are on the connection and could read a type mapped here.</param>
    /// <param name="Types">The types in the order and spelling the level lists them.</param>
    public sealed record MappedLevel(LevelId Level, int UnitCount, IReadOnlyList<MappedType> Types)
    {
        /// <summary>The write-back set up beside this level; null when the level has none.</summary>
        public WriteBackAppliesTo? WriteBackScope { get; init; }
    }
}
