using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [GraphQLName("Level")]
    public sealed record LevelAnswer(int Level, int Ordinal, string UnitSingular, string UnitPlural, string ItemSingular, string ItemPlural, int UnitCount)
    {
        public static LevelAnswer Of(LevelView view)
            => new(view.Level.ToNumber(), view.Ordinal, view.UnitSingular, view.UnitPlural, view.ItemSingular, view.ItemPlural, view.UnitCount);
    }
}
