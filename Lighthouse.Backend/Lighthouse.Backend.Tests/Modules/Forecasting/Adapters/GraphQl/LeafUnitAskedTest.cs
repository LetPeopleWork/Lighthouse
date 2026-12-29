using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.GraphQl
{
    [TestFixture]
    public class LeafUnitAskedTest
    {
        // The last row is a unit deleted between the two reads of one question.
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(1, true)]
        public void A_unit_that_is_gone_is_refused_as_not_found(int level, bool stillThereAtFirst)
        {
            var unit = new UnitId(LevelId.FromNumber(level), 7);
            var units = Mock.Of<IUnitReader>(reader => reader.Exists(unit) == stillThereAtFirst);

            var refusal = Assert.Throws<GraphQLException>(() => units.FindLeafUnit(unit));

            Assert.That(
                refusal.Errors.Select(error => (error.Code, error.Message)),
                Is.EqualTo(new[] { (UnitRefusalCodes.NotFound, "No such unit.") }));
        }
    }
}
