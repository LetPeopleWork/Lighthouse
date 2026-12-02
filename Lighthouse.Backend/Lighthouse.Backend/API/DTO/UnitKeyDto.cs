using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>A unit on the wire: the stored key of its level and its id, since Team and Portfolio ids overlap.</summary>
    public sealed record UnitKeyDto(string Level, int Id)
    {
        public UnitId ToUnitId() => new(Level, Id);
    }
}
