using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A unit that stops reading item types once a mapping is copied.</summary>
    [GraphQLName("UnitStoppingReading")]
    public sealed record UnitStoppingReadingAnswer(int Level, int Number, string Name, IReadOnlyList<string> Types)
    {
        internal static UnitStoppingReadingAnswer Of(UnitStoppingReading unit) => new(unit.Unit.Level.ToNumber(), unit.Unit.Number, unit.Name, unit.Types);
    }
}
