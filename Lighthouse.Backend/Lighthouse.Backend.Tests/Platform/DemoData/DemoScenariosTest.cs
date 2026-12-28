using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models.DemoData;
using Lighthouse.Backend.Platform.DemoData;

namespace Lighthouse.Backend.Tests.Platform.DemoData
{
    public class DemoScenariosTest
    {
        private static readonly TestCaseData[] WhatEachScenarioBrings =
        [
            Scenario("When Will This Be Done?", premium: false, [DemoTeamNames.GoodThroughput], [DemoProjectNames.EpicForecast]),
            Scenario("Too Much WIP", premium: false, [DemoTeamNames.ConstantlyIncreasingWip], []),
            Scenario("Product Launch", premium: false, [DemoTeamNames.GoodThroughput, DemoTeamNames.ConstantlyIncreasingWip], [DemoProjectNames.LaunchAlignment]),
            Scenario("Flow in Scrum", premium: true, [DemoTeamNames.SpikedThroughput], []),
            Scenario("It's Not Always What It Seems", premium: true, [DemoTeamNames.OldItems, DemoTeamNames.PartTimeWork], []),
            Scenario("Dependencies", premium: true,
                [DemoTeamNames.GoodThroughput, DemoTeamNames.PartTimeWork, DemoTeamNames.OldItems, DemoTeamNames.NoThroughput, DemoTeamNames.ThinThroughput],
                [DemoProjectNames.ProjectWithDependencies]),
            Scenario("Quarterly Planning", premium: true, [DemoTeamNames.GoodThroughput], [DemoProjectNames.QuarterlyPlanning]),
            Scenario("New Product Initiative", premium: true, [DemoTeamNames.GoodThroughput], [DemoProjectNames.NewProductInitiative]),
            Scenario("Shared Features", premium: true, [DemoTeamNames.ConstantlyIncreasingWip], [DemoProjectNames.LaunchAlignment, DemoProjectNames.NewProductInitiative]),
            Scenario("Three Levels", premium: true,
                [DemoTeamNames.GoodThroughput, DemoTeamNames.ConstantlyIncreasingWip],
                [DemoProjectNames.EpicForecast, DemoProjectNames.LaunchAlignment],
                DemoTopLevelUnitNames.Artemis, DemoTopLevelUnitNames.Odyssey),
        ];

        [TestCaseSource(nameof(WhatEachScenarioBrings))]
        public void A_scenario_brings_its_units_on_every_level_and_says_whether_it_needs_Premium(
            string title, bool premium, string[] leafUnits, string[] upperUnits, string[] topLevelUnits)
        {
            var scenario = AllScenarios().Single(candidate => candidate.Title == title);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(scenario.IsPremium, Is.EqualTo(premium));
                Assert.That(scenario.Teams, Is.EquivalentTo(leafUnits));
                Assert.That(scenario.Projects, Is.EquivalentTo(upperUnits));
                Assert.That(scenario.TopLevelUnits, Is.EquivalentTo(topLevelUnits));
            }
        }

        [Test]
        public void Every_offered_scenario_has_a_title_and_a_description()
        {
            Assert.That(AllScenarios(), Has.All.Matches<DemoDataScenario>(scenario => !string.IsNullOrWhiteSpace(scenario.Title) && !string.IsNullOrWhiteSpace(scenario.Description)));
        }

        private static List<DemoDataScenario> AllScenarios()
        {
            var subject = new DemoScenarios();

            return [.. subject.GetFreeScenarios(), .. subject.GetPremiumScenarios()];
        }

        private static TestCaseData Scenario(string title, bool premium, string[] leafUnits, string[] upperUnits, params string[] topLevelUnits)
            => new TestCaseData(title, premium, leafUnits, upperUnits, topLevelUnits).SetArgDisplayNames(title);
    }
}
