using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Platform.DemoData
{
    public class DemoDataClearance
    {
        private readonly IUnitReader units;
        private readonly IUnitStore unitStore;
        private readonly IConnectionReader connectionReader;
        private readonly IConnectionStore connectionStore;
        private readonly IDemoLevels demoLevels;

        public DemoDataClearance(
            IUnitReader units, IUnitStore unitStore, IConnectionReader connectionReader, IConnectionStore connectionStore, IDemoLevels demoLevels)
        {
            this.units = units;
            this.unitStore = unitStore;
            this.connectionReader = connectionReader;
            this.connectionStore = connectionStore;
            this.demoLevels = demoLevels;
        }

        public async Task ClearExistingData()
        {
            await ClearProjects();
            await ClearTeams();
            await demoLevels.KeepOnlyTheTeamsAndTheLevelRightAboveThem();
            await ClearWorkTrackingSystemConnections();
        }

        private async Task ClearWorkTrackingSystemConnections()
        {
            var connections = connectionReader.All();
            foreach (var connection in connections)
            {
                connectionStore.Remove(connection.Id);
            }

            await connectionStore.SaveChanges();
        }

        private async Task ClearTeams()
        {
            var teams = units.AllTeams();
            foreach (var team in teams)
            {
                unitStore.Remove(UnitId.ForTeam(team.Id));
            }

            await unitStore.SaveChanges();
        }

        private async Task ClearProjects()
        {
            var projects = units.AllPortfolios();
            foreach (var project in projects)
            {
                unitStore.Remove(UnitId.ForPortfolio(project.Id));
            }

            await unitStore.SaveChanges();
        }
    }
}
