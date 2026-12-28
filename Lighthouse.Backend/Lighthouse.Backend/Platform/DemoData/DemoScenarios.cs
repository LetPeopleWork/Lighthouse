using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models.DemoData;

namespace Lighthouse.Backend.Platform.DemoData
{
    public class DemoScenarios
    {
        public List<DemoDataScenario> GetFreeScenarios()
        {
            var freeScenarios = new List<DemoDataScenario>();

            var whenWillItBeDone = CreatesScenario(0, "When Will This Be Done?", "One Team, one project with a a set of Epics, and the question: When can we get it?");
            whenWillItBeDone.Teams.Add(DemoTeamNames.GoodThroughput);
            whenWillItBeDone.Projects.Add(DemoProjectNames.EpicForecast);
            freeScenarios.Add(whenWillItBeDone);

            var overloadedTeams = CreatesScenario(1, "Too Much WIP", "A team that is super busy, but progress is slow.");
            overloadedTeams.Teams.Add(DemoTeamNames.ConstantlyIncreasingWip);
            freeScenarios.Add(overloadedTeams);

            var productLaunch = CreatesScenario(2, "Product Launch", "Two teams, one product they work on together. When can we launch?");
            productLaunch.Teams.Add(DemoTeamNames.GoodThroughput);
            productLaunch.Teams.Add(DemoTeamNames.ConstantlyIncreasingWip);
            productLaunch.Projects.Add(DemoProjectNames.LaunchAlignment);
            freeScenarios.Add(productLaunch);

            return freeScenarios;
        }

        public List<DemoDataScenario> GetPremiumScenarios()
        {
            var premiumScenarios = new List<DemoDataScenario>();

            var scrumTeam = CreatesScenario(10, "Flow in Scrum", "A team that is focusing on delivering at the end of their Sprint. What does it do to their flow?");
            scrumTeam.IsPremium = true;

            scrumTeam.Teams.Add(DemoTeamNames.SpikedThroughput);
            premiumScenarios.Add(scrumTeam);

            var itsNotAlwaysWhatItSeems = CreatesScenario(11, "It's Not Always What It Seems", "Two teams that look a certain way on first glance. Explore all Flow Metrics to get a full picture and don't draw conclusions before.");
            itsNotAlwaysWhatItSeems.IsPremium = true;
            itsNotAlwaysWhatItSeems.Teams.Add(DemoTeamNames.OldItems);
            itsNotAlwaysWhatItSeems.Teams.Add(DemoTeamNames.PartTimeWork);
            premiumScenarios.Add(itsNotAlwaysWhatItSeems);

            var projectDependencies = CreatesScenario(12, "Dependencies", "Epics that wait on other Epics, and Epics several Teams work on. Which dependencies can Lighthouse act on, and which not?");
            projectDependencies.IsPremium = true;

            projectDependencies.Teams.Add(DemoTeamNames.GoodThroughput);
            projectDependencies.Teams.Add(DemoTeamNames.PartTimeWork);
            projectDependencies.Teams.Add(DemoTeamNames.OldItems);

            // Shares the first Epic with two teams that can be forecast, so that Epic shows what happens
            // when one contributing team has no throughput at all: no honest date, rather than a date
            // computed from the teams that do have one.
            projectDependencies.Teams.Add(DemoTeamNames.NoThroughput);

            // Shares the second Epic, with just enough history to forecast but not enough to trust -
            // the insufficient-data signal, which composes with the unknown state rather than replacing it.
            projectDependencies.Teams.Add(DemoTeamNames.ThinThroughput);

            projectDependencies.Projects.Add(DemoProjectNames.ProjectWithDependencies);

            premiumScenarios.Add(projectDependencies);

            var quarterlyPlanning = CreatesScenario(13, "Quarterly Planning", "See how a Quarterly Planning could look like for a Team that uses Monte Carlo Forecasts");
            quarterlyPlanning.IsPremium = true;

            quarterlyPlanning.Teams.Add(DemoTeamNames.GoodThroughput);
            quarterlyPlanning.Projects.Add(DemoProjectNames.QuarterlyPlanning);

            premiumScenarios.Add(quarterlyPlanning);

            var newProductInitiative = CreatesScenario(14, "New Product Initiative", "Look at how you could forecast if you don't have any refined Features yet");
            newProductInitiative.IsPremium = true;

            newProductInitiative.Teams.Add(DemoTeamNames.GoodThroughput);
            newProductInitiative.Projects.Add(DemoProjectNames.NewProductInitiative);

            premiumScenarios.Add(newProductInitiative);

            // Both CSVs carry the same ORI-101 Feature, so this is the only seeded Feature belonging to two
            // Portfolios at once. The rule for moving a Feature in a shared order can only be tried on a Feature
            // that belongs to two units one level up at once. Premium is forced, not chosen:
            // UpperUnitUpdater refuses to refresh a second Portfolio unlicensed, so a free variant would seed empty.
            var sharedFeature = CreatesScenario(15, "Shared Features", "Two portfolios that both work on the same Feature. Where does shared work sit in the order?");
            sharedFeature.IsPremium = true;

            sharedFeature.Teams.Add(DemoTeamNames.ConstantlyIncreasingWip);

            sharedFeature.Projects.Add(DemoProjectNames.LaunchAlignment);
            sharedFeature.Projects.Add(DemoProjectNames.NewProductInitiative);

            premiumScenarios.Add(sharedFeature);

            // A third level needs Premium, so this scenario is Premium whatever it shows. Its Programs hold Objectives that
            // Epics of both Portfolios name as their parent, and one Objective that nothing names, so the level shows a
            // blended date, a date it cannot forecast, and Epics without a parent.
            var threeLevels = CreatesScenario(16, "Three Levels", "Two Teams, two Portfolios, and Programs above them. How do dates and progress add up across the levels?");
            threeLevels.IsPremium = true;

            threeLevels.Teams.Add(DemoTeamNames.GoodThroughput);
            threeLevels.Teams.Add(DemoTeamNames.ConstantlyIncreasingWip);
            threeLevels.Projects.Add(DemoProjectNames.EpicForecast);
            threeLevels.Projects.Add(DemoProjectNames.LaunchAlignment);
            threeLevels.TopLevelUnits.Add(DemoTopLevelUnitNames.Artemis);
            threeLevels.TopLevelUnits.Add(DemoTopLevelUnitNames.Odyssey);

            premiumScenarios.Add(threeLevels);

            return premiumScenarios;
        }

        private DemoDataScenario CreatesScenario(int id, string title, string description)
        {
            return new DemoDataScenario
            {
                Id = id,
                Title = title,
                Description = description,
                IsPremium = false,
            };
        }
    }
}
