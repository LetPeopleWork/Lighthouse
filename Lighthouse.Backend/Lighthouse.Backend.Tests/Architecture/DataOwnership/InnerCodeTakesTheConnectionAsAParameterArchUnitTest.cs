using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Inner code is handed a unit's tracker connection. Ten inner services must never ask the connection reader themselves,
    /// which is what would read the connection once per row or per item. The rule reads the compiled code: a mention in a
    /// lambda, an async method or a nested type counts for the type that wrote it. Made-up types prove each way of asking
    /// is seen and that taking a connection as a parameter is not.
    /// </summary>
    [TestFixture]
    public class InnerCodeTakesTheConnectionAsAParameterArchUnitTest
    {
        private const string TheMadeUpNamespace = "Lighthouse.Backend.Tests.Architecture.MadeUpInnerCode";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(InnerCodeTakesTheConnectionAsAParameterArchUnitTest).Assembly));

        private static readonly string TheConnectionReader = typeof(IConnectionReader).FullName!;

        private static readonly string[] TheInnerServicesThatNeverAskForAConnection =
        [
            "Lighthouse.Backend.Modules.Forecasting.Application.WriteBack.WriteBackTriggerService",
            "Lighthouse.Backend.Modules.Forecasting.Application.WriteBack.WriteBackValueCalculator",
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
    }
}

namespace Lighthouse.Backend.Tests.Architecture.MadeUpInnerCode
{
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
