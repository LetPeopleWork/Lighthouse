using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A unit that reads an item type.</summary>
    [GraphQLName("MappingReader")]
    public sealed record MappingReaderAnswer(int Level, int Number, string Name)
    {
        internal static MappingReaderAnswer Of(UnitReading reading) => new(reading.Unit.Level.ToNumber(), reading.Unit.Number, reading.Name);
    }
}
