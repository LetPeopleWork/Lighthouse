using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>A unit that reads no item types.</summary>
    public sealed record UnitReadingNoTypes(LevelId Level, int Id, string Name, int ConnectionId);
}
