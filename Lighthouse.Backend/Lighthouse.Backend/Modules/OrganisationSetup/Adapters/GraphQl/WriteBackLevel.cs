using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A level is named by its number in the schema. Only the two lowest levels are written back.</summary>
    internal static class WriteBackLevel
    {
        public static WriteBackAppliesTo StoredAs(int number)
        {
            var level = LevelId.FromNumber(number);
            if (level == LevelId.Team)
            {
                return WriteBackAppliesTo.Team;
            }

            return level == LevelId.Portfolio
                ? WriteBackAppliesTo.Portfolio
                : throw new GraphQLException(ErrorBuilder.New().SetMessage($"Level {number} takes no write-back. Name level 1 or 2.").SetCode("invalid-request").Build());
        }

        public static int NumberOf(WriteBackAppliesTo appliesTo)
            => (appliesTo == WriteBackAppliesTo.Team ? LevelId.Team : LevelId.Portfolio).ToNumber();
    }
}
