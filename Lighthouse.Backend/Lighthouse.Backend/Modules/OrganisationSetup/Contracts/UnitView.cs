using Lighthouse.Backend.Models;
namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public sealed record UnitView(UnitId Id, string Name, int ConnectionId, bool NeedsItemTypes = false);
}
