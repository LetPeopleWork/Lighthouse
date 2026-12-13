using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Background;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Over the whole production assembly, only the composition root, the repositories folder and the two unit
    /// adapters depend on a repository of Teams or Portfolios. The refresh of a unit is started through the one
    /// refresh port, so the two per-level updater interfaces no longer exist, and only the refresh pipeline itself
    /// talks to the refresh steps. The four Forecasting types that use only the portfolio repository's own named
    /// reads do not count: those reads are a narrowed port of their own.
    /// </summary>
    [TestFixture]
    public class NoOneReachesTheUnitTablesExceptThePortsArchUnitTest
    {
        private const string WholeAssembly = ".*";

        private static readonly string[] RemovedUpdaterInterfaces =
        [
            "Lighthouse.Backend.Services.Interfaces.Update.ITeamUpdater",
            "Lighthouse.Backend.Services.Interfaces.Update.IPortfolioUpdater",
        ];

        private static readonly Type[] TypesThatStartAUnitRefresh =
        [
            typeof(UnitSettingsService),
            typeof(DemoController),
            typeof(LeafUnitCollectionEndpoints),
            typeof(UpperUnitCollectionEndpoints),
            typeof(ConnectionFetchShapeChangedUpdateTriggerHandler),
            typeof(TeamDeletedForecastRetriggerHandler),
        ];

        private static readonly Type[] TypesAllowedToUseTheRefreshSteps =
        [
            typeof(UnitUpdater),
            typeof(TeamUpdater),
            typeof(PortfolioUpdater),
            typeof(WorkItemsModule),
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(UnitRepositoryRecognition).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }

            if (TestModule.IsValueCreated)
            {
                TestModule.Value.Dispose();
            }
        }

        [Test]
        public void No_production_type_reads_or_writes_a_team_or_portfolio_through_a_repository()
        {
            var dependents = UnitRepositoryRecognition.DependentsIn(ProductionModule.Value, WholeAssembly);

            Assert.That(
                dependents,
                Is.Empty,
                $"These production types still reach the Team or Portfolio table through a repository: {string.Join(", ", dependents)}. " +
                "A repository hands every caller every member of the table, and a query to build on. " +
                "Make each type take the unit reader (the unit store for a write), or the unit refresh port to start a refresh, and keep the repositories to the composition root and the two adapters.");
        }

        [Test]
        public void The_scan_names_every_way_of_reaching_the_unit_tables_and_only_those()
        {
            var dependents = UnitRepositoryRecognition.DependentsIn(TestModule.Value, UnitRepositoryRecognition.ControlsNamespacePattern)
                .Where(typeName => typeName.StartsWith($"{typeof(UnitRepositoryRecognition.Controls).FullName}+", StringComparison.Ordinal))
                .ToList();

            Assert.That(
                dependents,
                Is.EquivalentTo(UnitRepositoryRecognition.Controls.ThatDepend),
                "The guard must name a constructor argument, a resolved generic argument, the concrete repository and a call to an inherited member, " +
                "and leave alone the portfolio repository's own named reads and the repositories of other tables. " +
                "Fix the recognition so that exactly the four controls that reach the unit tables are named.");
        }

        [Test]
        public void No_team_or_portfolio_updater_interface_exists()
        {
            var leftovers = ProductionModule.Value.GetTypes()
                .Where(type => RemovedUpdaterInterfaces.Contains(type.FullName, StringComparer.Ordinal))
                .Select(type => type.FullName)
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.That(
                leftovers,
                Is.Empty,
                $"These per-level updater interfaces still exist: {string.Join(", ", leftovers)}. " +
                "A refresh is started through the unit refresh port with the unit's id. " +
                "Delete the interfaces, point their callers at the refresh port and register the updater classes as refresh steps.");
        }

        [Test]
        public void Every_type_that_starts_a_unit_refresh_does_so_through_the_unit_refresh_port()
        {
            var viaThePort = OutermostDependentsOn(type => type.FullName == typeof(IUnitRefresh).FullName);
            var viaAnUpdaterInterface = OutermostDependentsOn(type => RemovedUpdaterInterfaces.Contains(type.FullName));
            var viaTheConcreteUpdater = OutermostDependentsOn(type => type.FullName == typeof(UnitUpdater).FullName)
                .Where(typeName => typeName != typeof(UnitUpdater).FullName && typeName != typeof(WorkItemsModule).FullName);

            var problems = TypesThatStartAUnitRefresh.Select(type => type.FullName!)
                .SelectMany(typeName => new[]
                {
                    viaThePort.Contains(typeName) ? null : $"{typeName} does not use the unit refresh port",
                    viaAnUpdaterInterface.Contains(typeName) ? $"{typeName} still uses a per-level updater interface" : null,
                })
                .Concat(viaTheConcreteUpdater.Select(typeName => $"{typeName} uses the concrete unit updater"))
                .OfType<string>()
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.That(
                problems,
                Is.Empty,
                $"A unit refresh must be started through the unit refresh port with the unit's id: {string.Join("; ", problems)}. " +
                "Callers that reach a refresh by a per-level interface or the concrete updater split the one way of asking for a refresh. " +
                "Make each of these types take the unit refresh port and call it with the unit id; only the module registration may name the concrete updater.");
        }

        private static HashSet<string> OutermostDependentsOn(Func<TypeReference, bool> isTarget)
            => IlDependencies.DependentsIn(ProductionModule.Value, WholeAssembly, isTarget)
                .Select(dependent => dependent.TypeName.Split('+')[0])
                .ToHashSet(StringComparer.Ordinal);

        [Test]
        public void Only_the_refresh_pipeline_talks_to_the_refresh_steps()
        {
            var allowed = TypesAllowedToUseTheRefreshSteps.Select(type => type.FullName!).ToHashSet(StringComparer.Ordinal);

            var strangers = IlDependencies.DependentsIn(ProductionModule.Value, WholeAssembly, type => type.FullName == typeof(IUnitRefreshSteps).FullName)
                .Select(dependent => dependent.TypeName)
                .Where(typeName => !allowed.Contains(typeName.Split('+')[0]))
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.That(
                strangers,
                Is.Empty,
                $"These types call the refresh steps directly: {string.Join(", ", strangers)}. " +
                "The refresh steps are the pipeline's own seam, and a caller that skips the unit refresh port bypasses its guard. " +
                "Make each of them trigger the refresh through the unit refresh port instead.");
        }
    }
}
