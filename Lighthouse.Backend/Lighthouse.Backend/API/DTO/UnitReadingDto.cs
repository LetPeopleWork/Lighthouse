using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record UnitReadingDto(int Level, int Id, string Name)
    {
        public static UnitReadingDto From(UnitReading reading) => new(new LevelId(reading.Unit.Level).ToNumber(), reading.Unit.Number, reading.Name);
    }
}
