using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>What an admin changes on a stored connection. A part that is null was not sent and stays as it is stored.</summary>
    public sealed record ConnectionEdit(int ConnectionId, string Name, string SignInMethod, IReadOnlyList<ConnectionOptionInput>? Options, Guid? Version)
    {
        public IReadOnlyList<AdditionalFieldDefinition>? AdditionalFields { get; init; }

        public IReadOnlyList<WriteBackMappingDefinition>? WriteBackMappings { get; init; }

        public ISentConnectionDefaults? Defaults { get; init; }

        /// <summary>The fields this same edit adds, by the negative number the sender gave each, so that a default of the edit can name one.</summary>
        public IReadOnlyDictionary<int, AdditionalFieldDefinition> NewFieldsByPlaceholder { get; init; } = new Dictionary<int, AdditionalFieldDefinition>();

        /// <summary>Whether the units whose fetch the edit changes are updated right after it.</summary>
        public bool StartUpdates { get; init; } = true;

        /// <summary>An edit without a version, as an older client sends it, is never outdated.</summary>
        public bool IsOutdatedFor(WorkTrackingSystemConnection stored) => Version is { } read && read != stored.ConcurrencyToken;
    }
}
