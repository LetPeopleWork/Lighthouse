using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DemoData;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Platform.DemoData
{
    public class DemoUnits
    {
        private static readonly NewLevelWords TopLevelWords = new("Program", "Programs", "Objective", "Objectives");

        private readonly IUnitStore unitStore;
        private readonly IDemoDataFactory demoDataFactory;
        private readonly ILeafCapacityStore leafCapacityStore;
        private readonly IDefaultSizeGuessStore defaultSizeGuessStore;
        private readonly IRefinementSettingsStore refinementSettings;
        private readonly IDemoLevels demoLevels;

        public DemoUnits(
            IUnitStore unitStore, IDemoDataFactory demoDataFactory, ILeafCapacityStore leafCapacityStore, IDefaultSizeGuessStore defaultSizeGuessStore, IRefinementSettingsStore refinementSettings, IDemoLevels demoLevels)
        {
            this.unitStore = unitStore;
            this.demoDataFactory = demoDataFactory;
            this.leafCapacityStore = leafCapacityStore;
            this.defaultSizeGuessStore = defaultSizeGuessStore;
            this.refinementSettings = refinementSettings;
            this.demoLevels = demoLevels;
        }

        public async Task<IReadOnlyDictionary<string, Portfolio>> AddProjectsForSceanrios(IEnumerable<DemoDataScenario> scenariosToLoad, WorkTrackingSystemConnection workTrackingSystemConnection)
        {
            var addedProjects = new Dictionary<string, Portfolio>();

            foreach (var scenario in scenariosToLoad)
            {
                await AddPortfoliosForScenario(workTrackingSystemConnection, addedProjects, scenario);
            }

            await unitStore.SaveChanges();

            return addedProjects;
        }

        private async Task AddPortfoliosForScenario(WorkTrackingSystemConnection workTrackingSystemConnection, Dictionary<string, Portfolio> addedProjects, DemoDataScenario scenario)
        {
            var projectNames = scenario.Projects.Distinct();

            var notAddedProjects = projectNames.Where(p => !addedProjects.ContainsKey(p)).ToList();

            foreach (var projectName in notAddedProjects)
            {
                var project = demoDataFactory.CreateDemoProject(projectName);
                project.WorkTrackingSystemConnectionId = workTrackingSystemConnection.Id;

                unitStore.Add(project);
                await defaultSizeGuessStore.StageForNewPortfolioFromItsColumns(project, CancellationToken.None);

                addedProjects.Add(projectName, project);
            }
        }

        public async Task AddTopLevelUnitsForScenarios(IEnumerable<DemoDataScenario> scenariosToLoad, WorkTrackingSystemConnection workTrackingSystemConnection)
        {
            var names = scenariosToLoad.SelectMany(scenario => scenario.TopLevelUnits).Distinct().ToList();
            if (names.Count == 0 || await demoLevels.ALevelAboveTheOneRightAboveTheTeams(TopLevelWords) is not { } topLevel)
            {
                return;
            }

            foreach (var name in names)
            {
                var unit = demoDataFactory.CreateDemoTopLevelUnit(name, topLevel);
                unit.WorkTrackingSystemConnectionId = workTrackingSystemConnection.Id;
                unitStore.Add(unit);
            }

            await unitStore.SaveChanges();
        }

        public async Task<Dictionary<string, Team>> AddTeamsForScenarios(IEnumerable<DemoDataScenario> scenariosToLoad, WorkTrackingSystemConnection workTrackingSystemConnection)
        {
            var teamNames = scenariosToLoad.SelectMany(s => s.Teams).Distinct();
            var addedTeams = new Dictionary<string, Team>();

            foreach (var teamName in teamNames)
            {
                var team = demoDataFactory.CreateDemoTeam(teamName);

                team.WorkTrackingSystemConnectionId = workTrackingSystemConnection.Id;

                unitStore.Add(team);
                await leafCapacityStore.StageForNewTeamFromItsColumns(team, CancellationToken.None);
                if (demoDataFactory.CreateDemoRefinementSettings(teamName) is { } refinement)
                {
                    refinementSettings.Stage(team, refinement);
                }

                addedTeams.Add(teamName, team);
            }

            await unitStore.SaveChanges();

            return addedTeams;
        }
    }
}
