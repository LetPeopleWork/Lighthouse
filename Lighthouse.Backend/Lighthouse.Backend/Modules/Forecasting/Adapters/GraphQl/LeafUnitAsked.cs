using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    internal static class LeafUnitAsked
    {
        /// <summary>
        /// Null for an upper unit, which finishes no items of its own. A unit that its level does not have is refused:
        /// it may have been deleted since the request began, and null would say that the level has no forecast.
        /// </summary>
        public static Team? FindLeafUnit(this IUnitReader units, UnitId unit)
        {
            if (!units.Exists(unit))
            {
                throw NoSuchUnit();
            }

            return unit.IsTeam ? units.FindTeam(unit.Number) ?? throw NoSuchUnit() : null;
        }

        private static GraphQLException NoSuchUnit()
            => new(ErrorBuilder.New().SetMessage("No such unit.").SetCode(UnitRefusalCodes.NotFound).Build());
    }
}
