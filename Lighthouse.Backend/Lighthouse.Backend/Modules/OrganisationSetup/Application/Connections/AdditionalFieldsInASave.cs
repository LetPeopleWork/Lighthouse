using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>
    /// Looks after a connection's Additional Fields while the connection is saved: a field something still uses is not
    /// given up, and the fields the tracker supplies itself are always there.
    /// </summary>
    public sealed class AdditionalFieldsInASave(
        IPredefinedAdditionalFields predefinedAdditionalFields,
        DefaultsNamingFields defaultsNamingFields,
        IUnitReader unitReader)
    {
        // Read from the database rather than from what this request has loaded, so a Team or Portfolio saved
        // with the field after this save was opened still blocks its removal. A setting that follows a default
        // holds no value of its own, so only the owners that chose the field themselves are found here. A list
        // is stored as text and the old column holds only its first field, so neither can be filtered on: every
        // owner of the connection is read, and the removed fields are matched against them in memory.
        public async Task<List<AdditionalFieldInUse>> RemovedButStillInUse(ConnectionSaveHandle handle, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(handle);
            var removed = handle.RemovedFields();
            if (removed.Count == 0)
            {
                return [];
            }

            var connection = handle.Connection;
            return AdditionalFieldInUse.AmongTheRemoved(
                removed, await defaultsNamingFields.On(connection, cancellationToken), [.. WhatEachTeamOwnsOn(connection.Id), .. WhatEachPortfolioOwnsOn(connection.Id)],
                connection.WriteBackMappingDefinitions.Select(mapping => mapping.AdditionalFieldDefinitionId));
        }

        public void KeepTheTrackersOwnOn(WorkTrackingSystemConnection connection)
        {
            ArgumentNullException.ThrowIfNull(connection);
            connection.RegisterPredefinedFields(predefinedAdditionalFields.For(connection));
        }

        private List<OwnerNamingFields> WhatEachTeamOwnsOn(int connectionId)
            => [.. unitReader.TeamOwnershipOnConnection(connectionId).Select(team => new OwnerNamingFields(team.Name, team.OwnFieldIds))];

        private List<OwnerNamingFields> WhatEachPortfolioOwnsOn(int connectionId)
            => [.. unitReader.PortfolioOwnershipOnConnection(connectionId).Select(portfolio => new OwnerNamingFields(portfolio.Name, portfolio.OwnFieldIds))];
    }
}
