using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.API.DTO
{
    public sealed record UnitReadingDto(int Level, int Id, string Name)
    {
        public static UnitReadingDto From(UnitReading reading) => new(reading.Unit.Level.ToNumber(), reading.Unit.Number, reading.Name);
    }
}
