using ArchUnitNET.NUnit;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Mono.Cecil;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class ConnectionHealthSingleWriterArchUnitTest
    {
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        private const string Because =
            "A verdict is recorded in two places and only two - a refresh for that connection ended, and " +
            "an administrator pressed Test connection - and both go through ConnectionHealthCheck. A " +
            "second writer is how two answers to 'is this credential working' start disagreeing, and an " +
            "administrator who has met two answers stops believing either. That is what the OAuth-only " +
            "aggregator this replaced was deleted for rather than generalised. The row itself, its " +
            "repository and the database context carry it; nothing else may reach for it. If a new path " +
            "genuinely needs to record a verdict, take IConnectionHealthCheck instead. " +
            "ConnectionHealthQuery reads verdicts to show them and writes none. Program is " +
            "exempt because naming a type is how a composition root registers it, which is the opposite " +
            "of a second writer.";

        [Test]
        public void NoProductionTypeButTheHealthCheckAndTheHealthQueryKnowHowAVerdictIsRecorded()
        {
            Classes()
                .That().AreNot(typeof(ConnectionHealthCheck))
                .And().AreNot(typeof(ConnectionHealthQuery))
                .And().AreNot(typeof(ConnectionHealthVerdictRepository))
                .And().AreNot(typeof(LighthouseAppContext))
                .And().AreNot(typeof(Program))
                .Should().NotDependOnAny(typeof(ConnectionHealthVerdict))
                .Because(Because)
                .Check(Architecture);
        }

        [Test]
        public void TheHealthQueryOnlyReadsVerdicts()
        {
            var calls = CallsCompiledInto(typeof(ConnectionHealthQuery));
            var repositoryCalls = calls
                .Where(call => call.DeclaringType.GetElementType().Namespace == typeof(ConnectionHealthVerdictRepository).Namespace)
                .Select(call => call.Name)
                .Distinct();
            var verdictChanges = calls
                .Where(call => call.DeclaringType.FullName == typeof(ConnectionHealthVerdict).FullName
                    && (call.Name == ".ctor" || call.Name.StartsWith("set_", StringComparison.Ordinal)))
                .Select(call => call.Name);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(repositoryCalls, Is.EquivalentTo(new[]
                {
                    nameof(ConnectionHealthVerdictRepository.GetAll),
                    nameof(ConnectionHealthVerdictRepository.VerdictOf),
                }), "Showing health may only read the verdicts. Writing and claiming belong to ConnectionHealthCheck.");
                Assert.That(verdictChanges, Is.Empty, "Showing health neither makes nor changes a verdict. Move that to ConnectionHealthCheck.");
            }
        }

        private static List<MethodReference> CallsCompiledInto(Type type)
        {
            var written = IlDependencies.ReadModule(type.Assembly).GetType(type.FullName);

            return new[] { written }.Concat(written.NestedTypes)
                .SelectMany(part => part.Methods)
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions)
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .ToList();
        }
    }
}
