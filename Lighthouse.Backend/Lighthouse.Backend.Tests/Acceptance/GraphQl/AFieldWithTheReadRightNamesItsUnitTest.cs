using HotChocolate;
using HotChocolate.Execution.Configuration;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// The read right belongs to one unit. A field that asks for it without saying which unit cannot be checked, so
    /// Lighthouse builds no schema with it.
    /// </summary>
    [TestFixture]
    public class AFieldWithTheReadRightNamesItsUnitTest
    {
        private static readonly TestCaseData[] FieldsThatNameNoUnit =
        [
            FieldFrom<NamesNothing>("namesNothing").SetArgDisplayNames("neither level nor number"),
            FieldFrom<NamesTheLevelOnly>("namesTheLevelOnly").SetArgDisplayNames("a level without a number"),
            FieldFrom<NamesTheNumberOnly>("namesTheNumberOnly").SetArgDisplayNames("a number without a level"),
        ];

        [TestCaseSource(nameof(FieldsThatNameNoUnit))]
        public void A_field_that_does_not_say_which_unit_stops_the_schema_and_is_named(Action<IRequestExecutorBuilder> withTheField, string field)
        {
            Assert.That(async () => await TheSchemaLighthouseBuilds.With(withTheField),
                Throws.InstanceOf<SchemaException>().With.Message.Contains($"Query.{field}"),
                $"WHAT: the schema was built with the field {field}, or the refusal does not name it. WHY: nobody can check a right on a unit that is not named. HOW: refuse the schema and say which field is wrong.");
        }

        private static TestCaseData FieldFrom<TFields>(string field) where TFields : class
            => new((Action<IRequestExecutorBuilder>)(schema => schema.AddTypeExtension<TFields>()), field);

        [ExtendObjectType("Query")]
        private sealed class NamesNothing
        {
            [UnitRead]
            public string GetNamesNothing() => string.Empty;
        }

        [ExtendObjectType("Query")]
        private sealed class NamesTheLevelOnly
        {
            [UnitRead]
            public string GetNamesTheLevelOnly(int level) => $"{level}";
        }

        [ExtendObjectType("Query")]
        private sealed class NamesTheNumberOnly
        {
            [UnitRead]
            public string GetNamesTheNumberOnly(int number) => $"{number}";
        }
    }
}
