using System.Reflection;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Factories
{
    /// <summary>
    /// An Epic of a demo Portfolio that names a parent names an Objective of a demo Program, so the Programs show dates
    /// and progress rolled up from those Epics rather than parents nobody can find.
    /// </summary>
    [TestFixture]
    public class DemoDataParentLinksTest
    {
        private static readonly LevelId AboveThePortfolios = LevelId.FromNumber(3);

        [Test]
        public async Task Every_parent_an_Epic_of_a_demo_Portfolio_names_is_an_Objective_of_a_demo_Program()
        {
            var objectives = new HashSet<string>();
            foreach (var program in NamesOf(typeof(DemoTopLevelUnitNames)))
            {
                var unit = Subject.CreateDemoTopLevelUnit(program, AboveThePortfolios);
                objectives.UnionWith((await FeaturesOf(unit)).Select(objective => objective.ReferenceId));
            }

            var parents = new List<string>();
            foreach (var portfolio in NamesOf(typeof(DemoProjectNames)))
            {
                parents.AddRange((await FeaturesOf(Subject.CreateDemoProject(portfolio))).Select(epic => epic.ParentReferenceId).Where(parent => parent.Length > 0));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parents, Is.Not.Empty, "No Epic of a demo Portfolio names a parent, so the check proves nothing.");
                Assert.That(parents.Where(parent => !objectives.Contains(parent)).Distinct(), Is.Empty, "WHAT: an Epic names a parent no demo Program holds. WHY: its Program could not roll it up. HOW: name an Objective from a Program file under Factories/DemoData, or leave the Parent column empty.");
            }
        }

        [Test]
        public void A_demo_Program_sits_on_the_level_it_is_created_for_and_holds_Objectives()
        {
            var program = Subject.CreateDemoTopLevelUnit(DemoTopLevelUnitNames.Artemis, AboveThePortfolios);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(LevelId.Of(program), Is.EqualTo(AboveThePortfolios));
                Assert.That(program.WorkItemTypes, Is.EqualTo(new List<string> { "Objective" }));
            }
        }

        private static DemoDataFactory Subject
            => new(new WorkTrackingSystemFactory(Mock.Of<ILogger<WorkTrackingSystemFactory>>()), new FakeLighthouseClock(DateTimeOffset.UtcNow));

        private static async Task<IReadOnlyList<Feature>> FeaturesOf(Portfolio unit)
        {
            unit.StoredOn = Subject.CreateDemoWorkTrackingSystemConnection();
            var features = await new CsvWorkTrackingConnector(Mock.Of<ILogger<CsvWorkTrackingConnector>>()).GetFeaturesForPortfolio(unit.OnItsConnection(), CancellationToken.None);
            return [.. features];
        }

        private static IEnumerable<string> NamesOf(Type namesClass)
            => namesClass.GetProperties(BindingFlags.Public | BindingFlags.Static).Select(property => (string)property.GetValue(null)!);
    }
}
