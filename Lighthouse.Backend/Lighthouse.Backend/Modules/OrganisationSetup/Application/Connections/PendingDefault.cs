using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>A default a save pointed at a field it added, named in the error if it could not follow.</summary>
    internal sealed record PendingDefault(ConnectionFieldDefault Default, AdditionalFieldDefinition Field);
}
