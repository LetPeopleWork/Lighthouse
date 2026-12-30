using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>What an admin enters for a connection that is not stored yet.</summary>
    public sealed record NewConnection(string Name, WorkTrackingSystems Tracker, string SignInMethod, IReadOnlyList<ConnectionOptionInput> Options)
    {
        public IReadOnlyList<AdditionalFieldDefinition> AdditionalFields { get; init; } = [];

        public IReadOnlyList<WriteBackMappingDefinition> WriteBackMappings { get; init; } = [];

        /// <summary>A stored connection's id is given only to check what is entered against what is stored; creating one gives none.</summary>
        public WorkTrackingSystemConnection AsConnection(IConnectionAddress address, int storedConnectionId = 0)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Id = storedConnectionId,
                Name = Name,
                WorkTrackingSystem = Tracker,
                AuthenticationMethodKey = SignInMethod,
            };
            connection.Options.AddRange(address.CleanedIn(Tracker, Options));
            connection.AdditionalFieldDefinitions.AddRange(AdditionalFields);
            connection.WriteBackMappingDefinitions.AddRange(WriteBackMappings);

            return connection;
        }
    }
}
