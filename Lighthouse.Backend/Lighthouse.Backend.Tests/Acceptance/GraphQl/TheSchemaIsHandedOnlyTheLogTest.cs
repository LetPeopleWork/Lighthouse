using Lighthouse.Backend.Tests.Architecture;
using Microsoft.Extensions.Logging;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// The GraphQL scenarios share one schema, and pass the log on to the scenario that is asking. Anything else the schema
    /// were handed would come from the shared services unnoticed, and a scenario's stand-in for it would be ignored.
    /// </summary>
    [TestFixture]
    public class TheSchemaIsHandedOnlyTheLogTest
    {
        private const string TheHandingOver = "AddApplicationService";

        [Test]
        public void The_schema_is_handed_no_service_but_the_log()
        {
            var handedOver = IlDependencies.ReadModule(typeof(Program).Assembly).Types
                .SelectMany(WithItsNestedTypes)
                .SelectMany(type => type.Methods)
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions)
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .Where(called => called.Name == TheHandingOver)
                .Select(called => called is GenericInstanceMethod generic ? generic.GenericArguments[0].FullName : $"a service named some other way: {called.FullName}")
                .ToList();

            Assert.That(handedOver, Is.EquivalentTo([typeof(ILoggerFactory).FullName]),
                $"WHAT: the product hands the GraphQL schema these services: [{string.Join(", ", handedOver)}]. WHY: the tests share one built schema and pass on only the log to the scenario that asks, so any other service would be the same for every scenario. HOW: let the code resolve the service from the request instead, or pass it on per scenario in the shared test schema and name it here.");
        }

        private static IEnumerable<TypeDefinition> WithItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(WithItsNestedTypes)];
    }
}
