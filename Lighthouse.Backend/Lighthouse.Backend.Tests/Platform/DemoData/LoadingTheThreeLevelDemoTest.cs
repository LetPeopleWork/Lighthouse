using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Tests.Platform.DemoData
{
    /// <summary>
    /// The Three Levels scenario adds a level of Programs on top of the Teams and Portfolios, through the same level
    /// administration a System Admin uses, and puts its two Programs on it. Loading any scenario starts again from the Teams
    /// and the level right above them, so a third level never outlives the scenario that brought it.
    /// </summary>
    [TestFixture]
    public class LoadingTheThreeLevelDemoTest
    {
        private const string ThreeLevels = "Three Levels";

        private static readonly string[] ProgramWords = ["Program", "Programs", "Objective", "Objectives"];

        private static readonly string[] BothPrograms = ["Program Artemis", "Program Odyssey"];

        private static readonly string[] BothPortfolios = ["Project Apollo", "Project Orion"];

        private static readonly string[] OnlyApollo = ["Project Apollo"];

        private ServicePortHarness harness = null!;

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task Loading_the_Three_Levels_scenario_adds_a_level_of_Programs_on_top_and_puts_both_Programs_on_it()
        {
            await GivenTheApplicationHasStarted(premium: true);

            await WhenTheScenarioIsLoaded(ThreeLevels);

            var levels = await LevelsHeld();
            var top = levels.MaxBy(level => level.Position)!;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(levels, Has.Count.EqualTo(3), "WHAT: the Three Levels scenario did not leave three levels. WHY: it shows Programs above the Portfolios. HOW: add a level on top before the Programs are added.");
                Assert.That(new[] { top.UnitSingular, top.UnitPlural, top.ItemSingular, top.ItemPlural }, Is.EqualTo(ProgramWords));
                Assert.That(UpperUnitNamesOn(top.Level), Is.EquivalentTo(BothPrograms));
                Assert.That(UpperUnitNamesRightAboveTheTeams(levels), Is.EquivalentTo(BothPortfolios));
            }
        }

        [Test]
        public async Task Loading_another_scenario_after_it_removes_the_level_of_Programs_with_its_units()
        {
            await GivenTheApplicationHasStarted(premium: true);
            await WhenTheScenarioIsLoaded(ThreeLevels);

            await WhenTheScenarioIsLoaded("When Will This Be Done?");

            var levels = await LevelsHeld();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(levels, Has.Count.EqualTo(2), "WHAT: a level of the Three Levels scenario outlived the next load. WHY: every scenario starts from the Teams and the level right above them, and a free installation may hold no more. HOW: remove every empty level above the one right above the Teams while clearing the demo data.");
                Assert.That(AllUpperUnitNames(), Is.EquivalentTo(OnlyApollo));
            }
        }

        [Test]
        public async Task Without_Premium_the_Three_Levels_scenario_loads_its_Teams_and_Portfolios_on_two_levels()
        {
            await GivenTheApplicationHasStarted(premium: false);

            await WhenTheScenarioIsLoaded(ThreeLevels);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await LevelsHeld(), Has.Count.EqualTo(2), "WHAT: a third level was added without Premium. WHY: more than two levels need Premium. HOW: add the level only through the level administration, which refuses it.");
                Assert.That(AllUpperUnitNames(), Is.EquivalentTo(BothPortfolios));
            }
        }

        private async Task GivenTheApplicationHasStarted(bool premium)
        {
            harness = UnitPorts.NewHarness(services => AddWhatTheDemoNeeds(services, premium));
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task WhenTheScenarioIsLoaded(string title)
        {
            using var scope = harness.NewScope();
            var demoData = scope.ServiceProvider.GetRequiredService<IDemoDataService>();
            await demoData.LoadScenarios(demoData.GetAllScenarios().Single(scenario => scenario.Title == title));
        }

        private async Task<IReadOnlyList<LevelView>> LevelsHeld()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            return read is StructureRead.Migrated migrated ? migrated.Structure.Levels : [];
        }

        private string[] UpperUnitNamesOn(LevelId level)
            => [.. AllUpperUnits().Where(unit => LevelId.Of(unit) == level).Select(unit => unit.Name)];

        private string[] UpperUnitNamesRightAboveTheTeams(IReadOnlyList<LevelView> levels)
            => UpperUnitNamesOn(levels.Single(level => level.Position.IsRightAboveTheLeaf).Level);

        private string[] AllUpperUnitNames() => [.. AllUpperUnits().Select(unit => unit.Name)];

        private List<Portfolio> AllUpperUnits()
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<IUnitReader>().AllPortfolios()];
        }

        private static void AddWhatTheDemoNeeds(IServiceCollection services, bool premium)
        {
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();
            services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IDemoDataFactory, DemoDataFactory>();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddScoped<ITerminologyStore, TerminologyStore>();
            services.AddScoped<TerminologySeeder>();
            services.AddScoped<ITerminologyService, TerminologyService>();
            services.AddScoped<SetUpLicence>();
            services.TryAddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            services.AddOrganisationStructure();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddSingleton(premium ? PortDoubles.PremiumLicence() : Mock.Of<ILicenseService>());
            services.AddDemoData();
        }
    }
}
