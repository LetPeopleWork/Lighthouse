using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public abstract record WriteBackMappingsOutcome
    {
        private WriteBackMappingsOutcome()
        {
        }

        public sealed record Read(IReadOnlyList<WriteBackMappingDefinition> Mappings, Guid ConcurrencyToken) : WriteBackMappingsOutcome;

        public sealed record Saved(IReadOnlyList<WriteBackMappingDefinition> Mappings, Guid ConcurrencyToken) : WriteBackMappingsOutcome;

        public sealed record ConnectionNotFound : WriteBackMappingsOutcome;

        public sealed record ChangedMeanwhile : WriteBackMappingsOutcome;

        public sealed record NotLicensed : WriteBackMappingsOutcome;

        public sealed record Refused(IReadOnlyList<string> Messages) : WriteBackMappingsOutcome;
    }
}
