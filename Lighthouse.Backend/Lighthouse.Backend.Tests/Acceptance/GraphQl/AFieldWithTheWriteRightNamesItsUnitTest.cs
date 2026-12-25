using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>A change asks for the write right on one unit, so a change that does not say which unit cannot be checked.</summary>
    [TestFixture]
    public class AFieldWithTheWriteRightNamesItsUnitTest
    {
        [Test]
        public void A_change_that_does_not_say_which_unit_stops_the_schema_and_is_named()
        {
            Assert.That(async () => await TheSchemaLighthouseBuilds.With(schema => schema.AddTypeExtension<ChangesNothingNamed>()),
                Throws.InstanceOf<SchemaException>().With.Message.Contains("Mutation.changesNothingNamed"),
                "WHAT: the schema was built with a change that names no unit, or the refusal does not name it. WHY: nobody can check a right on a unit that is not named. HOW: refuse the schema and say which field is wrong.");
        }

        [ExtendObjectType("Mutation")]
        private sealed class ChangesNothingNamed
        {
            [UnitWrite]
            public string GetChangesNothingNamed() => string.Empty;
        }
    }
}
