using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Inner code (the Application and Domain of a module, and the API helpers) is handed a unit's tracker connection and does not
    /// walk from the unit to it. Only the listed types read the connection of a Team or a Portfolio (also through the interface they share): two are not part of this move,
    /// and two are the entry points that load the unit and hand its connection down. The list is compared both ways, so a new reader
    /// is named and a listed type that stops reading is named too. Nine inner services must also never ask the connection reader
    /// themselves, which is what would read the connection once per row or per item. Both rules read the compiled code once: a read
    /// in a lambda, an async method or a nested type counts for the type that wrote it, and the same-named member of write-back
    /// mappings does not count. Made-up types prove each way of reading is seen and each way of not reading is not.
    /// </summary>
    [TestFixture]
    public class InnerCodeTakesTheConnectionAsAParameterArchUnitTest
    {
        private const string TheGetter = "get_WorkTrackingSystemConnection";

        private const string TheMadeUpNamespace = "Lighthouse.Backend.Tests.Architecture.MadeUpInnerCode";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(InnerCodeTakesTheConnectionAsAParameterArchUnitTest).Assembly));

        private static readonly HashSet<string> TheUnitsThatHoldAConnection =
        [
            typeof(Team).FullName!,
            typeof(Portfolio).FullName!,
            typeof(WorkTrackingSystemOptionsOwner).FullName!,
            typeof(IWorkTrackingSystemOptionsOwner).FullName!,
        ];

        private static readonly string TheConnectionReader = typeof(IConnectionReader).FullName!;

        private static readonly string[] TheTypesThatMayReadTheConnectionOfAUnit =
        [
            "Lighthouse.Backend.Modules.WorkItems.Domain.FetchFingerprint",
            "Lighthouse.Backend.Modules.WorkItems.Application.WorkItemService",
            "Lighthouse.Backend.Modules.Refinement.Application.RefinementViewQuery",
            "Lighthouse.Backend.Modules.Promises.Application.Policies.DeliveryForecastPublishingHandler",
        ];

        private static readonly string[] TheInnerServicesThatNeverAskForAConnection =
        [
            "Lighthouse.Backend.Modules.Forecasting.Application.WriteBack.WriteBackTriggerService",
            "Lighthouse.Backend.Modules.Forecasting.Application.ForecastFilterRuleService",
            "Lighthouse.Backend.Modules.WorkItems.Application.BlockedItemService",
            "Lighthouse.Backend.Modules.Refinement.Application.StageRuleHealing",
            "Lighthouse.Backend.Modules.Refinement.Application.StageRuleMatcher",
            "Lighthouse.Backend.Modules.Promises.Application.DeliveryRuleService",
            "Lighthouse.Backend.Modules.Promises.Application.DeliverySourceResolver",
            "Lighthouse.Backend.Modules.Promises.Application.DeliverySourceSyncService",
            "Lighthouse.Backend.Modules.Promises.Application.DeliveryForecastPublishingService",
        ];

        [Test]
        public void OnlyTheListedTypesReadTheConnectionOfAUnit_AndTheListShrinksWithTheCode()
        {
            var readers = TypesThatReadTheConnectionOfAUnit(ProductionModule.Value, TheInnerCodeNamespaces());

            InlineBaseline.AssertMatches(
                readers,
                TheTypesThatMayReadTheConnectionOfAUnit,
                "WHAT: inner code reads the connection through a Team, a Portfolio or the interface they share. WHY: a connection reached from the unit is read where nobody sees it, and once per row when it sits in a loop, and the unit cannot stop holding it. HOW: take the connection as a parameter and let the entry point that loaded the unit hand it down.");
        }

        [Test]
        public void TheInnerServicesNamedByTheRuleStillExist()
        {
            var existing = IlDependencies.TypesIn(ProductionModule.Value, TheInnerCodeNamespaces());

            var missing = TheInnerServicesThatNeverAskForAConnection
                .Where(name => !existing.Contains(name))
                .ToList();

            Assert.That(
                missing,
                Is.Empty,
                $"WHAT: these inner services were not found in the compiled code: {string.Join(", ", missing)}. WHY: a renamed or moved type drops out of the ban below and the ban then checks nothing for it. HOW: follow the rename in the list of inner services.");
        }

        [Test]
        public void NoInnerServiceAsksTheConnectionReaderItself()
        {
            var askers = TypesThatUseTheConnectionReader(ProductionModule.Value, TheInnerCodeNamespaces())
                .Intersect(TheInnerServicesThatNeverAskForAConnection, StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.That(
                askers,
                Is.Empty,
                $"WHAT: these inner services use the connection reader: {string.Join(", ", askers)}. WHY: a service that fetches a connection itself fetches it again for every row or item it is called for. HOW: take the connection as a parameter and let the entry point read it once.");
        }

        [TestCase("ReadsItInTheOrdinaryWay")]
        [TestCase("ReadsItWithANullConditional")]
        [TestCase("ReadsItInAPropertyPattern")]
        [TestCase("ReadsItInsideALambda")]
        [TestCase("ReadsItAfterAnAwait")]
        [TestCase("ReadsItThroughTheSharedBase")]
        [TestCase("ReadsItThroughTheOwnerInterface")]
        public void ATypeThatReadsTheConnectionOfAUnitIsNamed(string readerInTheMadeUpTypes)
        {
            var reader = $"{TheMadeUpNamespace}.{readerInTheMadeUpTypes}";

            var readers = TypesThatReadTheConnectionOfAUnit(TestModule.Value, TheMadeUpNamespaces());

            Assert.That(
                readers,
                Does.Contain(reader),
                $"WHAT: the rule did not name {reader}, which reads the connection of a unit (it named: {string.Join(", ", readers)}). WHY: a way of reading the connection that the rule cannot see lets inner code hold on to it unnoticed. HOW: read this kind of call as a get of the connection, counted against the type that wrote it.");
        }

        [TestCase("SetsTheConnectionOnly")]
        [TestCase("ReadsOnlyTheConnectionId")]
        [TestCase("ReadsTheSameNamedMemberOfAWriteBackMapping")]
        public void SettingTheConnection_ItsId_AndTheSameNamedMemberOfAMappingAreNotNamed(string typeInTheMadeUpTypes)
        {
            var type = $"{TheMadeUpNamespace}.{typeInTheMadeUpTypes}";

            var readers = TypesThatReadTheConnectionOfAUnit(TestModule.Value, TheMadeUpNamespaces());

            Assert.That(
                readers,
                Does.Not.Contain(type),
                $"WHAT: the rule named {type}, which does not read the connection of a Team or a Portfolio. WHY: a rule that names these fails the build for what inner code may do. HOW: count only a call of the connection getter declared on a Team, a Portfolio or their base.");
        }

        [Test]
        public void AnUnlistedReaderAndAListedTypeThatNoLongerReadsAreBothNamed()
        {
            var readers = TypesThatReadTheConnectionOfAUnit(TestModule.Value, TheMadeUpNamespaces());
            var listedButNotReading = $"{TheMadeUpNamespace}.ListedButNoLongerReading";

            var failure = Assert.Throws<AssertionException>(() => InlineBaseline.AssertMatches(readers, [listedButNotReading], "fix hint"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failure.Message, Does.Contain($"{TheMadeUpNamespace}.ReadsItInTheOrdinaryWay"), "WHAT: an unlisted reader was not named. WHY: a new reader would pass unseen. HOW: compare the readers found with the list and name each one that is not on it.");
                Assert.That(failure.Message, Does.Contain(listedButNotReading), "WHAT: a listed type that no longer reads was not named. WHY: a list that never shrinks stops saying what is left to move. HOW: name each listed type the scan did not find.");
            }
        }

        [TestCase("TakesTheReaderInItsConstructor")]
        [TestCase("AsksTheReaderInsideALambda")]
        [TestCase("AsksTheReaderAfterAnAwait")]
        public void ATypeThatAsksTheConnectionReaderIsNamed(string askerInTheMadeUpTypes)
        {
            var asker = $"{TheMadeUpNamespace}.{askerInTheMadeUpTypes}";

            var askers = TypesThatUseTheConnectionReader(TestModule.Value, TheMadeUpNamespaces());

            Assert.That(
                askers,
                Does.Contain(asker),
                $"WHAT: the ban did not name {asker}, which uses the connection reader (it named: {string.Join(", ", askers)}). WHY: a way of using the reader that the ban cannot see lets a service read the connection once per row. HOW: count every mention of the reader in a signature or a body, against the type that wrote it.");
        }

        [Test]
        public void ATypeThatTakesAConnectionAsAParameterIsNotNamedByTheBan()
        {
            var innocent = $"{TheMadeUpNamespace}.TakesTheConnectionAsAParameter";

            var askers = TypesThatUseTheConnectionReader(TestModule.Value, TheMadeUpNamespaces());

            Assert.That(
                askers,
                Does.Not.Contain(innocent),
                $"WHAT: the ban named {innocent}, which only takes a connection as a parameter. WHY: that is what inner code is meant to do. HOW: ban only the connection reader, not the connection.");
        }

        private static string TheInnerCodeNamespaces()
            => @"^Lighthouse\.Backend\.Modules\.[^.]+\.(Application|Domain)(\..+)?$|^Lighthouse\.Backend\.API\.Helpers$";

        private static string TheMadeUpNamespaces()
            => $"^{TheMadeUpNamespace.Replace(".", @"\.")}$";

        private static IReadOnlyList<string> TypesThatUseTheConnectionReader(ModuleDefinition module, string namespacePattern)
            => [.. IlDependencies.DependentsIn(module, namespacePattern, type => type.FullName == TheConnectionReader).Select(dependent => dependent.TypeName).Order(StringComparer.Ordinal)];

        private static IReadOnlyList<string> TypesThatReadTheConnectionOfAUnit(ModuleDefinition module, string namespacePattern)
            => [.. module.Types
                .Where(type => IlDependencies.ResidesInNamespaceMatching(type, namespacePattern))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(method => method.HasBody && method.Body.Instructions.Any(CallsTheGetter)))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static bool CallsTheGetter(Instruction instruction)
            => instruction.OpCode.Code is Code.Call or Code.Callvirt
               && instruction.Operand is MethodReference called
               && called.Name == TheGetter
               && TheUnitsThatHoldAConnection.Contains(called.DeclaringType.FullName);

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}

namespace Lighthouse.Backend.Tests.Architecture.MadeUpInnerCode
{
    internal sealed class ReadsItInTheOrdinaryWay
    {
        public string? NameOf(Team team) => team.WorkTrackingSystemConnection.Name;
    }

    internal sealed class ReadsItWithANullConditional
    {
        public string? NameOf(Portfolio portfolio) => portfolio.WorkTrackingSystemConnection?.Name;
    }

    internal sealed class ReadsItInAPropertyPattern
    {
        public bool IsOnAConnection(Team team) => team is { WorkTrackingSystemConnection: not null };
    }

    internal sealed class ReadsItInsideALambda
    {
        public Func<Team, string?> Later() => team => team.WorkTrackingSystemConnection.Name;
    }

    internal sealed class ReadsItAfterAnAwait
    {
        public async Task<string?> NameOf(Team team)
        {
            await Task.Yield();
            return team.WorkTrackingSystemConnection.Name;
        }
    }

    internal sealed class ReadsItThroughTheSharedBase
    {
        public string? NameOf(WorkTrackingSystemOptionsOwner unit) => unit.WorkTrackingSystemConnection.Name;
    }

    internal sealed class ReadsItThroughTheOwnerInterface
    {
        public string? NameOf(IWorkTrackingSystemOptionsOwner owner) => owner.WorkTrackingSystemConnection.Name;
    }

    internal sealed class SetsTheConnectionOnly
    {
        public void Put(IWorkTrackingSystemOptionsOwner owner, WorkTrackingSystemConnection connection) => owner.WorkTrackingSystemConnection = connection;
    }

    internal sealed class ReadsOnlyTheConnectionId
    {
        public int IdOf(Team team) => team.WorkTrackingSystemConnectionId;
    }

    internal sealed class ReadsTheSameNamedMemberOfAWriteBackMapping
    {
        public string? NameOf(Lighthouse.Backend.Models.WriteBack.WriteBackMappingDefinition mapping) => mapping.WorkTrackingSystemConnection?.Name;
    }

    internal sealed class TakesTheReaderInItsConstructor(IConnectionReader connections)
    {
        public int Count() => connections.All().Count;
    }

    internal sealed class AsksTheReaderInsideALambda
    {
        public Func<IConnectionReader, int, bool> Later() => (connections, id) => connections.Exists(id);
    }

    internal sealed class AsksTheReaderAfterAnAwait
    {
        public async Task<bool> Ask(IConnectionReader connections, int id)
        {
            await Task.Yield();
            return connections.Exists(id);
        }
    }

    internal sealed class TakesTheConnectionAsAParameter
    {
        public string NameOf(WorkTrackingSystemConnection connection) => connection.Name;
    }
}
