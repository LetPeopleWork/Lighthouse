using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Models
{
    /// <summary>Whether a named Cycle Time can still be used is worked out from the states the unit has now.</summary>
    [TestFixture(OwnerType.Team)]
    [TestFixture(OwnerType.Portfolio)]
    public class UnitCycleTimeDefinitionValidityTest(OwnerType level)
    {
        [Test]
        public void A_definition_is_listed_as_invalid_while_one_of_its_boundary_states_is_gone_and_is_kept()
        {
            Unit unit = level == OwnerType.Team ? new Team() : new Portfolio();
            var definition = new CycleTimeDefinition { Id = 1, Name = "Implementation to Done", StartState = "Implementation", EndState = "Done" };
            unit.ToDoStates = ["Backlog"];
            unit.DoingStates = ["Implementation"];
            unit.DoneStates = ["Done"];
            unit.CycleTimeDefinitions = [definition];
            var asSaved = Listed(unit);

            unit.DoingStates = ["Coding"];
            var withoutItsStart = Listed(unit);

            definition.StartState = "Backlog";
            var editedToAStateTheUnitHas = Listed(unit);

            unit.DoneStates = ["Released"];
            var withoutItsEnd = Listed(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asSaved, Is.EqualTo((1, true)), "as saved");
                Assert.That(withoutItsStart, Is.EqualTo((1, false)), "without its start state");
                Assert.That(editedToAStateTheUnitHas, Is.EqualTo((1, true)), "after the edit");
                Assert.That(withoutItsEnd, Is.EqualTo((1, false)), "without its end state");
            }
        }

        private static (int Listed, bool IsValid) Listed(Unit unit)
        {
            var definitions = new SettingsAsRead(unit is Team leafUnit
                ? leafUnit.OnAConnectionWithoutDefaults()
                : ((Portfolio)unit).OnAConnectionWithoutDefaults()).CycleTimeDefinitions;

            return (definitions.Count, definitions.Single().IsValid);
        }

        private sealed class SettingsAsRead(UnitOnItsConnection unitOnItsConnection) : SettingsOwnerDtoBase(unitOnItsConnection);
    }
}
