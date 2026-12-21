using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    /// <summary>The value an admin sends for one shared setting of a level, in the shape that setting holds.</summary>
    public abstract record LevelDefaultValue
    {
        private LevelDefaultValue()
        {
        }

        public sealed record OfParentSources(IReadOnlyList<ParentSourceEntry> Entries) : LevelDefaultValue;

        public sealed record OfEstimation(EstimationBundle Bundle) : LevelDefaultValue;

        public sealed record OfField(int? AdditionalFieldDefinitionId) : LevelDefaultValue;
    }
}
