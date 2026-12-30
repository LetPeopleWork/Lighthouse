using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>A connection a client sends, in the terms the connection's own changes are asked in.</summary>
    public static class ConnectionAsSent
    {
        public static NewConnection ToNewConnection(this WorkTrackingSystemConnectionDto sent)
        {
            var newFields = new NewAdditionalFieldTargets();

            // The fields are created before the mappings, because a mapping can name a field sent beside it.
            return new NewConnection(sent.Name, sent.WorkTrackingSystem, sent.AuthenticationMethodKey, OptionsOf(sent))
            {
                AdditionalFields = [.. (sent.AdditionalFieldDefinitions ?? []).Select(newFields.CreateField)],
                WriteBackMappings = [.. (sent.WriteBackMappingDefinitions ?? []).Select(newFields.CreateMapping)],
            };
        }

        public static ConnectionEdit ToEdit(this WorkTrackingSystemConnectionDto sent, int connectionId, bool startUpdates)
        {
            var newFields = new NewAdditionalFieldTargets();

            return new ConnectionEdit(connectionId, sent.Name, sent.AuthenticationMethodKey, sent.LeavesTheOptionsOut ? null : OptionsOf(sent), sent.ConcurrencyToken)
            {
                AdditionalFields = sent.AdditionalFieldDefinitions?.Select(newFields.CreateField).ToList(),
                WriteBackMappings = sent.WriteBackMappingDefinitions?.Select(newFields.CreateMapping).ToList(),
                NewFieldsByPlaceholder = newFields.ByPlaceholderId,
                Defaults = sent.Defaults,
                StartUpdates = startUpdates,
            };
        }

        private static List<ConnectionOptionInput> OptionsOf(WorkTrackingSystemConnectionDto sent)
            => [.. sent.Options.Select(option => new ConnectionOptionInput(option.Key, option.Value, option.IsSecret, option.IsOptional))];
    }
}
