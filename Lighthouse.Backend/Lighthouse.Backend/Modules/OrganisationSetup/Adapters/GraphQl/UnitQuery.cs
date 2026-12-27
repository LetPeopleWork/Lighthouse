using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class UnitQuery
    {
        [UnitRead]
        [Cost(10)]
        [SafeToCompress]
        public UnitId? GetUnit(int level, int number, IUnitReader units)
        {
            var unit = new UnitId(LevelId.FromNumber(level), number);
            if (!units.Exists(unit))
            {
                throw new GraphQLException(ErrorBuilder.New().SetMessage("No such unit.").SetCode(UnitRefusalCodes.NotFound).Build());
            }

            return unit;
        }
    }
}
