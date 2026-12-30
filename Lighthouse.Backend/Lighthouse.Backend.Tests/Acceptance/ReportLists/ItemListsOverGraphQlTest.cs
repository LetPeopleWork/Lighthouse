using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Acceptance.ReportSettings;

namespace Lighthouse.Backend.Tests.Acceptance.ReportLists
{
    /// <summary>
    /// The names of a unit's additional fields, which a list uses to head their columns. Whoever may read the unit is told
    /// them, and nobody else.
    /// </summary>
    [TestFixture]
    public class ItemListsOverGraphQlTest : ReportSettingsAtTheSchemaTest
    {
        private const string FieldNames = "query ItemFields($level: Int!, $number: Int!) { unit(level: $level, number: $number) { itemFields { id name } } }";

        [TestCase(Leaf, TestName = "A reader of a unit of the lowest level is told the names of its additional fields")]
        [TestCase(Upper, TestName = "A reader of an upper unit is told the names of its additional fields")]
        public async Task A_reader_of_the_unit_is_told_the_names_of_its_additional_fields(int level)
        {
            await GivenTheUnits();
            var id = await GivenAnAdditionalField(level, "Target Date");
            await GivenAnAdditionalField(level == Leaf ? Upper : Leaf, "Cost Centre");
            await GivenInesMayRead(new UnitId(LevelId.FromNumber(level), NumberOn(level)));

            var answer = await WhenAsked(Ines, FieldNames, Unit(level));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Does.Contain($$"""{"id":{{id}},"name":"Target Date"}"""), $"WHAT: the question was answered {answer}. WHY: a column of a field is headed by the field's name, also for somebody who does not administer the connection. HOW: answer itemFields to whoever may read the unit.");
                Assert.That(answer, Does.Not.Contain("Cost Centre"), $"WHAT: the question was answered {answer}. WHY: a unit's items carry only the fields of its own connection. HOW: answer the fields of that connection alone.");
            }
        }

        [Test]
        public async Task Somebody_who_may_not_read_the_unit_is_told_no_field_name()
        {
            await GivenTheUnits();
            await GivenAnAdditionalField(Leaf, "Target Date");
            await GivenInesMayRead(new UnitId(LevelId.FromNumber(Upper), NumberOn(Upper)));

            var allowed = await WhenAsked(Alex, FieldNames, Unit(Leaf));
            var refused = await WhenAsked(Ines, FieldNames, Unit(Leaf));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(allowed, Does.Contain("Target Date"), $"WHAT: the question was answered {allowed}. WHY: a reader is told the names. HOW: offer itemFields on the unit.");
                Assert.That(refused, Does.Contain("errors").And.Not.Contain("Target Date"), $"WHAT: the question was answered {refused}. WHY: what a unit's items carry is for those who may read the unit. HOW: check the unit before answering.");
            }
        }

        private async Task<int> GivenAnAdditionalField(int level, string name)
        {
            var field = new AdditionalFieldDefinition { DisplayName = name, Reference = "customfield_10001" };
            await Seed(context => context.WorkTrackingSystemConnections
                .Single(connection => connection.Name == $"Connection of Checkout {level}-{NumberOn(level)}")
                .AdditionalFieldDefinitions.Add(field));
            return field.Id;
        }
    }
}
