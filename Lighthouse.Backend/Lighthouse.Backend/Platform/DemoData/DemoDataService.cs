using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DemoData;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Platform.DemoData
{
    public class DemoDataService : IDemoDataService
    {
        private readonly List<DemoDataScenario> scenarios = [];

        private readonly IConnectionStore connectionStore;
        private readonly IDemoDataFactory demoDataFactory;
        private readonly DemoDataClearance clearance;
        private readonly DemoUnits demoUnits;
        private readonly DemoDeliveries deliveries;
        private readonly DemoVotes votes;

        public DemoDataService(
            IConnectionStore connectionStore, IDemoDataFactory demoDataFactory, DemoScenarios demoScenarios, DemoDataClearance clearance, DemoUnits demoUnits, DemoDeliveries deliveries, DemoVotes votes)
        {
            this.connectionStore = connectionStore;
            this.demoDataFactory = demoDataFactory;
            this.clearance = clearance;
            this.demoUnits = demoUnits;
            this.deliveries = deliveries;
            this.votes = votes;

            scenarios.AddRange(demoScenarios.GetFreeScenarios());
            scenarios.AddRange(demoScenarios.GetPremiumScenarios());
        }

        public IEnumerable<DemoDataScenario> GetAllScenarios()
        {
            return scenarios;
        }

        public async Task LoadScenarios(params DemoDataScenario[] scenariosToLoad)
        {
            await clearance.ClearExistingData();

            var workTrackingSystemConnection = await AddDemoWorkTrackingSystemConnection();
            var addedTeams = await demoUnits.AddTeamsForScenarios(scenariosToLoad, workTrackingSystemConnection);

            var addedPortfolios = await demoUnits.AddProjectsForScenarios(scenariosToLoad, workTrackingSystemConnection);
            await demoUnits.AddTopLevelUnitsForScenarios(scenariosToLoad, workTrackingSystemConnection);

            await deliveries.SeedDemoDeliveryWithBurnup(addedPortfolios);
            await deliveries.SeedMultiTeamDelivery(addedPortfolios);
            votes.SeedDemoSizingVotes(addedTeams);
        }

        private async Task<WorkTrackingSystemConnection> AddDemoWorkTrackingSystemConnection()
        {
            var demoWorkTrackingSystemConnection = demoDataFactory.CreateDemoWorkTrackingSystemConnection();
            connectionStore.Add(demoWorkTrackingSystemConnection);

            await connectionStore.SaveChanges();

            return demoWorkTrackingSystemConnection;
        }
    }
}
