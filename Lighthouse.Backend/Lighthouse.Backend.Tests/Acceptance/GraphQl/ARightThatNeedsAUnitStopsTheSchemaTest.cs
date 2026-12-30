using System.Reflection;
using System.Reflection.Emit;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// A field can ask for a right that belongs to no unit, such as System Admin. A right on a unit asked for that way could
    /// never be checked, because nothing says which unit, so Lighthouse builds no schema with it.
    /// </summary>
    [TestFixture]
    public class ARightThatNeedsAUnitStopsTheSchemaTest
    {
        private const string TheMark = "Lighthouse.Backend.Modules.Access.Contracts.NeedsRightAttribute";

        private static readonly RbacGuardRequirement[] RightsOnAUnit =
        [
            RbacGuardRequirement.TeamRead,
            RbacGuardRequirement.TeamWrite,
            RbacGuardRequirement.TeamContribute,
            RbacGuardRequirement.PortfolioRead,
            RbacGuardRequirement.PortfolioWrite,
        ];

        private static readonly RbacGuardRequirement[] RightsOnNoUnit = [.. Enum.GetValues<RbacGuardRequirement>().Except(RightsOnAUnit)];

        [TestCaseSource(nameof(RightsOnAUnit))]
        public void A_field_that_asks_for_a_right_on_a_unit_without_naming_one_stops_the_schema_and_is_named(RbacGuardRequirement right)
        {
            var fields = FieldsThatAskFor(right);

            Assert.That(async () => await TheSchemaLighthouseBuilds.With(schema => schema.AddTypeExtension(fields)),
                Throws.InstanceOf<SchemaException>().With.Message.Contains($"Query.asksFor{right}"),
                "WHAT: the schema was built with this field, or the refusal does not name it. WHY: the right is on a unit and nothing says which one, so it would never be granted. HOW: refuse the schema and say which field is wrong.");
        }

        [Test]
        public void Fields_that_ask_for_a_right_on_no_unit_are_built()
        {
            var fields = FieldsThatAskFor(RightsOnNoUnit);

            Assert.That(async () => await TheSchemaLighthouseBuilds.With(schema => schema.AddTypeExtension(fields)),
                Throws.Nothing,
                "WHAT: a right that belongs to no unit stops the schema. WHY: a field may ask for any of these. HOW: refuse only the rights that need a unit.");
        }

        // The compiler can only place a mark that exists, so the fields are made here and the mark is looked up by its name.
        private static Type FieldsThatAskFor(params RbacGuardRequirement[] rights)
        {
            var mark = typeof(UnitReadAttribute).Assembly.GetType(TheMark)?.GetConstructor([typeof(RbacGuardRequirement)]);
            Assert.That(mark, Is.Not.Null, $"WHAT: there is no {TheMark} that takes a right. WHY: a field cannot ask for a right that belongs to no unit. HOW: add the attribute to the Contracts of Access and let the access check read it.");

            var fields = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName($"FieldsWithRights{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run)
                .DefineDynamicModule("Fields")
                .DefineType("AsksForRights", TypeAttributes.Public | TypeAttributes.Class);
            fields.SetCustomAttribute(new CustomAttributeBuilder(typeof(ExtendObjectTypeAttribute).GetConstructor([typeof(string)])!, ["Query"]));

            foreach (var right in rights)
            {
                var field = fields.DefineMethod($"GetAsksFor{right}", MethodAttributes.Public | MethodAttributes.HideBySig, typeof(string), Type.EmptyTypes);
                field.SetCustomAttribute(new CustomAttributeBuilder(mark!, [right]));
                var body = field.GetILGenerator();
                body.Emit(OpCodes.Ldstr, string.Empty);
                body.Emit(OpCodes.Ret);
            }

            return fields.CreateType();
        }
    }
}
