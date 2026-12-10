using Lighthouse.Backend.Models;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A test puts a Team or a Portfolio on its tracker connection through one helper, so the day the unit stops holding the
    /// connection itself only that helper changes. Read from the compiled code of the test assembly, once: every call of the
    /// connection setter of a Team, a Portfolio or their shared base counts against the type that wrote it, lambdas, async
    /// methods and nested types included. The same-named member of options, additional fields and write-back mappings, reads
    /// of the connection and the connection's id are no offence. The helper is found by its declaring type, because a C#
    /// extension block compiles to a static class with nested marker types. The rule runs on made-up test types too, one
    /// planted offender per way of writing, so a rule that names nothing cannot pass, and a scan that finds no helper fails.
    /// </summary>
    [TestFixture]
    public class TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest
    {
        private const string TheHelperName = "UnitOnAConnection";

        private const int NamesShownInTheMessage = 5;

        private static readonly string TheSetter = $"set_{nameof(WorkTrackingSystemOptionsOwner.WorkTrackingSystemConnection)}";

        private static readonly HashSet<string> TheUnitsThatHoldAConnection =
        [
            typeof(Team).FullName!,
            typeof(Portfolio).FullName!,
            typeof(WorkTrackingSystemOptionsOwner).FullName!,
        ];

        private static readonly string TheMadeUpTypes = typeof(MadeUpTestsOnAConnection.TheMadeUpHelper).Namespace!;

        private static readonly string TheRealHelper = $"{typeof(TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest).Assembly.GetName().Name}.{TheHelperName}";

        private static readonly Lazy<IReadOnlyList<string>> EveryWriterOfTheSetter = new(() => WritersOfTheSetter(IlDependencies.ReadModule(typeof(TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest).Assembly)));

        [Test]
        public void NoTestPutsAUnitOnItsConnectionExceptThroughTheHelper()
        {
            var offenders = OffendersAmong(TheRealTestTypes(), TheRealHelper);

            Assert.That(offenders, Is.Empty, MessageFor(offenders));
        }

        [Test]
        public void TheHelperDoesPutAUnitOnItsConnection()
        {
            Assert.That(
                TheRealTestTypes().Contains(TheRealHelper),
                Is.True,
                $"WHAT: no code of the test assembly named {TheHelperName} sets the connection of a Team or a Portfolio. WHY: a rule that finds no helper passes over an empty scan, and the tests have nothing to go through. HOW: add the helper as one extension property on the owner of the connection, which sets the navigation.");
        }

        [TestCase("SetsItOnANewTeam")]
        [TestCase("SetsItOnAPortfolioAfterwards")]
        [TestCase("SetsItInsideALambda")]
        [TestCase("SetsItAfterAnAwait")]
        [TestCase("SetsItThroughTheSharedBase")]
        public void ATestTypeThatSetsTheConnectionItselfIsNamed(string writerInTheMadeUpTypes)
        {
            var writer = $"{TheMadeUpTypes}.{writerInTheMadeUpTypes}";

            var offenders = OffendersAmong(TheMadeUpTestTypes(), $"{TheMadeUpTypes}.{nameof(MadeUpTestsOnAConnection.TheMadeUpHelper)}");

            Assert.That(
                offenders,
                Does.Contain(writer),
                $"WHAT: the rule did not name {writer}, which sets the connection of a unit itself (it named: {string.Join(", ", offenders)}). WHY: a way of setting the connection that the rule cannot see lets a test hold the connection again. HOW: read this kind of call as a set of the connection, counted against the type that wrote it.");
        }

        [TestCase("ReadsTheConnection")]
        [TestCase("SetsOnlyTheConnectionId")]
        [TestCase("SetsTheSameNamedMemberOfAWriteBackMapping")]
        public void ReadingTheConnection_ItsId_AndTheSameNamedMemberOfAMappingAreNotNamed(string writerInTheMadeUpTypes)
        {
            var writer = $"{TheMadeUpTypes}.{writerInTheMadeUpTypes}";

            var offenders = OffendersAmong(TheMadeUpTestTypes(), $"{TheMadeUpTypes}.{nameof(MadeUpTestsOnAConnection.TheMadeUpHelper)}");

            Assert.That(
                offenders,
                Does.Not.Contain(writer),
                $"WHAT: the rule named {writer}, which does not set the connection of a Team or a Portfolio. WHY: a rule that names these fails the build for what the tests may do. HOW: count only a call of the connection setter declared on a Team, a Portfolio or their base.");
        }

        [Test]
        public void TheHelperItselfIsFoundAndIsNotAnOffender()
        {
            var helper = $"{TheMadeUpTypes}.{nameof(MadeUpTestsOnAConnection.TheMadeUpHelper)}";

            var types = TheMadeUpTestTypes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(types, Does.Contain(helper), "WHAT: the made-up helper was not found setting the connection. WHY: the rule then cannot tell a scan that sees the helper from an empty one. HOW: read the call in the helper like any other.");
                Assert.That(OffendersAmong(types, helper), Does.Not.Contain(helper), "WHAT: the helper was named as an offender. WHY: the one place that sets the connection is the rule's own answer. HOW: leave the helper out of the offenders.");
            }
        }

        [Test]
        public void ManyOffendersAreReportedWithTheirCountTheFirstHandfulAndThatTheRestFollow()
        {
            string[] names = [.. Enumerable.Range(1, 12).Select(number => $"Tests.Made{number:00}")];

            var message = MessageFor(names);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(message, Does.Contain("12 test types"), "WHAT: the message does not give the count. WHY: the maintainer needs the size of the work at a glance. HOW: state how many test types set the connection themselves.");
                Assert.That(message, Does.Contain("Tests.Made01").And.Contain("Tests.Made05"), "WHAT: the message does not name the first few test types. WHY: the maintainer must see who offends without opening a log. HOW: list the first five names.");
                Assert.That(message, Does.Not.Contain("Tests.Made06"), "WHAT: the message lists every offender. WHY: a message with hundreds of names cannot be read. HOW: cut the list after the first five.");
                Assert.That(message, Does.Contain("7 more"), "WHAT: the message does not say that more follow. WHY: a cut list looks complete otherwise. HOW: end the list with how many more there are.");
            }
        }

        private static IReadOnlyList<string> TheRealTestTypes()
            => [.. EveryWriterOfTheSetter.Value.Where(writer => !writer.StartsWith($"{TheMadeUpTypes}.", StringComparison.Ordinal))];

        private static IReadOnlyList<string> TheMadeUpTestTypes()
            => [.. EveryWriterOfTheSetter.Value.Where(writer => writer.StartsWith($"{TheMadeUpTypes}.", StringComparison.Ordinal))];

        private static IReadOnlyList<string> OffendersAmong(IReadOnlyList<string> writers, string theHelper)
            => [.. writers.Where(writer => writer != theHelper)];

        private static string MessageFor(IReadOnlyList<string> offenders)
            => offenders.Count == 0
                ? "No test sets the connection of a unit itself."
                : $"WHAT: {offenders.Count} test types set the connection of a Team or a Portfolio themselves: {string.Join(", ", offenders.Take(NamesShownInTheMessage))}{(offenders.Count > NamesShownInTheMessage ? $" and {offenders.Count - NamesShownInTheMessage} more follow" : string.Empty)}. WHY: while a test holds the connection of a unit itself, the unit cannot stop holding it without every test changing. HOW: put the unit on its connection with the {TheHelperName} helper.";

        private static IReadOnlyList<string> WritersOfTheSetter(ModuleDefinition module)
            => [.. module.Types
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(method => method.HasBody && method.Body.Instructions.Any(CallsTheSetter)))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static bool CallsTheSetter(Instruction instruction)
            => instruction.OpCode.Code is Code.Call or Code.Callvirt
               && instruction.Operand is MethodReference called
               && called.Name == TheSetter
               && TheUnitsThatHoldAConnection.Contains(called.DeclaringType.FullName);

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}

namespace Lighthouse.Backend.Tests.Architecture.MadeUpTestsOnAConnection
{
    internal sealed class TheMadeUpHelper
    {
        public void Put(WorkTrackingSystemOptionsOwner unit, WorkTrackingSystemConnection connection) => unit.WorkTrackingSystemConnection = connection;
    }

    internal sealed class SetsItOnANewTeam
    {
        public Team Make(WorkTrackingSystemConnection connection) => new() { WorkTrackingSystemConnection = connection };
    }

    internal sealed class SetsItOnAPortfolioAfterwards
    {
        public void Put(Portfolio portfolio, WorkTrackingSystemConnection connection) => portfolio.WorkTrackingSystemConnection = connection;
    }

    internal sealed class SetsItInsideALambda
    {
        public Action<Team> Later(WorkTrackingSystemConnection connection) => team => team.WorkTrackingSystemConnection = connection;
    }

    internal sealed class SetsItAfterAnAwait
    {
        public async Task Put(Team team, WorkTrackingSystemConnection connection)
        {
            await Task.Yield();
            team.WorkTrackingSystemConnection = connection;
        }
    }

    internal sealed class SetsItThroughTheSharedBase
    {
        public void Put(WorkTrackingSystemOptionsOwner unit, WorkTrackingSystemConnection connection) => unit.WorkTrackingSystemConnection = connection;
    }

    internal sealed class ReadsTheConnection
    {
        public string? NameOf(Team team) => team.WorkTrackingSystemConnection?.Name;
    }

    internal sealed class SetsOnlyTheConnectionId
    {
        public Team Make(int connectionId) => new() { WorkTrackingSystemConnectionId = connectionId };
    }

    internal sealed class SetsTheSameNamedMemberOfAWriteBackMapping
    {
        public Lighthouse.Backend.Models.WriteBack.WriteBackMappingDefinition Make(WorkTrackingSystemConnection connection) => new() { WorkTrackingSystemConnection = connection };
    }
}
