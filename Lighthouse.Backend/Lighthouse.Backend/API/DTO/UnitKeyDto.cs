using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>A unit on the wire: the number of its level and its id, since Team and Portfolio ids overlap.</summary>
    public sealed record UnitKeyDto(int Level, int Id)
    {
        public UnitId ToUnitId() => new(LevelId.FromNumber(Level).Key, Id);
    }
}
