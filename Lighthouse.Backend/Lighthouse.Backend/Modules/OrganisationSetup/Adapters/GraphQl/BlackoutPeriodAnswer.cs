using HotChocolate;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [GraphQLName("BlackoutPeriod")]
    public sealed record BlackoutPeriodAnswer(int Id, DateOnly Start, DateOnly End, string Description)
    {
        public static BlackoutPeriodAnswer Of(BlackoutPeriod period)
            => new(period.Id, period.Start, period.End, period.Description);
    }
}
