using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.Linear
{
    [Category("LinearIntegration")]
    public class LinearWorkTrackingConnectorTest : IntegrationFixture
    {
        [Test]
        public async Task ValidateConnection_GivenValidSettings_ReturnsTrue()
        {
            var subject = CreateSubject();

            var apiKey = Environment.GetEnvironmentVariable("LinearAPIKey") ?? throw new NotSupportedException("Can run test only if Environment Variable 'LinearAPIKey' is set!");

            var connectionSetting = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Linear, Name = "Test Setting" };
            connectionSetting.Options.AddRange([
                new WorkTrackingSystemConnectionOption { Key = LinearWorkTrackingOptionNames.ApiKey, Value = apiKey, IsSecret = true },
                ]);

            var result = await subject.ValidateConnection(connectionSetting);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.True);
                Assert.That(result.Code, Is.EqualTo("valid"));
                Assert.That(result.Message, Is.EqualTo("Connection validated successfully."));
            }
        }

        [Test]
        [TestCase("Yah-yah-yah, Coco Jamboo, yah-yah-yeh")]
        [TestCase("")]
        public async Task ValidateConnection_GivenInvalidApiKey_ReturnsFalse(string apiKey)
        {
            var subject = CreateSubject();

            var connectionSetting = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Linear, Name = "Test Setting" };
            connectionSetting.Options.AddRange([
                new WorkTrackingSystemConnectionOption { Key = LinearWorkTrackingOptionNames.ApiKey, Value = apiKey, IsSecret = true },
                ]);

            var result = await subject.ValidateConnection(connectionSetting);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.Message, Does.Contain("Linear"));
            }
        }

        [Test]
        public async Task ValidateTeamSettings_GivenValidTeamId_ReturnsTrue()
        {
            var subject = CreateSubject();

            var team = CreateTeam();

            var result = await subject.ValidateTeamSettings(team.OnItsConnection());

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        [TestCase("00000000-0000-0000-0000-000000000000")]
        [TestCase("")]
        public async Task ValidateTeamSettings_GivenInvalidTeamId_ReturnsFalse(string teamId)
        {
            var subject = CreateSubject();

            var team = CreateTeam();
            team.DataRetrievalValue = teamId;

            var result = await subject.ValidateTeamSettings(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.Message, Is.Not.Empty);
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_AllWorkItemsHaveIssueType()
        {
            var subject = CreateSubject();

            var team = CreateTeam();

            var workItems = await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItems.ToList(), Has.Count.GreaterThan(0));
                Assert.That(workItems.All(w => w.Type == "Issue"), Is.True);
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_FiltersForSpecifiedStates_ReturnsExpectedWorkItems()
        {
            var subject = CreateSubject();

            var team = CreateTeam();

            team.ToDoStates.Clear();
            team.DoingStates.Clear();

            var workItems = await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItems.Select(wi => wi.State), Is.All.EqualTo("Done"));
                var workItem = workItems.Single(wi => wi.ReferenceId == "lig-5");
                
                Assert.That(workItem.Name, Is.EqualTo("Customize settings"));
                Assert.That(workItem.State, Is.EqualTo("Done"));
                Assert.That(workItem.Type, Is.EqualTo("Issue"));
                Assert.That(workItem.ParentReferenceId, Is.Not.Null);
                Assert.That(workItem.Url, Is.EqualTo("https://linear.app/lighthousedemo/issue/LIG-5/customize-settings"));

                Assert.That(workItem.Order, Is.Not.Null);

                Assert.That(workItem.CreatedDate, Is.EqualTo(new DateTime(2025, 04, 23, 07, 12, 32, 958, DateTimeKind.Utc)));
                Assert.That(workItem.StartedDate, Is.EqualTo(new DateTime(2025, 04, 23, 08, 27, 38, 556, DateTimeKind.Utc)));
                Assert.That(workItem.ClosedDate, Is.EqualTo(new DateTime(2025, 04, 23, 08, 27, 38, 556, DateTimeKind.Utc)));
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_SetsOrderCorrect()
        {
            var subject = CreateSubject();

            var team = CreateTeam();

            team.DoneStates.Clear();

            var workItems = await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItems.ToList(), Has.Count.GreaterThan(1));
                var item1 = workItems.Single(x => x.ReferenceId == "lig-2");
                var item2 = workItems.Single(x => x.ReferenceId == "lig-13");

                var item1Order = double.Parse(item1.Order);
                var item2Order = double.Parse(item2.Order);

                Assert.That(item2Order, Is.GreaterThan(item1Order));
            }
        }

        [Test]
        public async Task ValidatePortfolioSettings_WorkspaceWithProjects_ReturnsTrue()
        {
            var subject = CreateSubject();

            var project = CreatePortfolio();

            var result = await subject.ValidatePortfolioSettings(project.OnItsConnection());

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public async Task ValidatePortfolioSettings_DataRetrievalValueIgnored_StillReturnsTrue()
        {
            var subject = CreateSubject();

            var project = CreatePortfolio();
            project.DataRetrievalValue = "NonExistentProject";

            var result = await subject.ValidatePortfolioSettings(project.OnItsConnection());

            Assert.That(result.IsValid, Is.True);
        }

        [Test]
        public async Task GetFeaturesForPortfolio_ReturnsProjectsAsFeatures()
        {
            var project = CreatePortfolio();

            var subject = CreateSubject();

            var features = await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(features, Has.Count.GreaterThan(0));
                Assert.That(features.All(f => f.Type == "Project"), Is.True);
                Assert.That(features.All(f => !string.IsNullOrEmpty(f.ReferenceId)), Is.True);
                Assert.That(features.All(f => !string.IsNullOrEmpty(f.Name)), Is.True);
            }
        }

        [Test]
        public async Task GetFeaturesForPortfolio_WithNonMatchingStates_ReturnsNoFeatures()
        {
            var project = CreatePortfolio();
            project.ToDoStates.Clear();
            project.DoingStates.Clear();
            project.DoneStates.Clear();
            project.ToDoStates.Add("NonExistentState");

            var subject = CreateSubject();

            var features = await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None);

            Assert.That(features, Has.Count.EqualTo(0));
        }

        [Test]
        public async Task GetFeaturesForPortfolio_FeaturesHaveStableProjectIdReference()
        {
            var project = CreatePortfolio();

            var subject = CreateSubject();

            var features = await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(features, Has.Count.GreaterThan(0));
                Assert.That(features.All(f => !string.IsNullOrEmpty(f.ReferenceId)), Is.True);
                Assert.That(features.All(f => f.ReferenceId != f.Name), Is.True, "ReferenceId should be a UUID, not a name");
            }
        }

        private static Team CreateTeam()
        {
            var connection = CreateConnection();

            var team = new Team
            {
                Name = "Test Team",
                DataRetrievalValue = "LighthouseDemo",
                StoredOn = connection
            };

            team.WorkItemTypes.Clear();
            team.WorkItemTypes.Add("Issue");

            team.ToDoStates.Clear();
            team.ToDoStates.Add("Backlog");
            team.ToDoStates.Add("Planned");

            team.DoingStates.Clear();
            team.DoingStates.Add("Development");
            team.DoingStates.Add("Resolved");

            team.DoneStates.Clear();
            team.DoneStates.Add("Done");

            return team;
        }

        private static Portfolio CreatePortfolio()
        {
            var connection = CreateConnection();

            var project = new Portfolio
            {
                Name = "Integration Test Project",
                DataRetrievalValue = string.Empty,
                StoredOn = connection
            };

            project.WorkItemTypes.Clear();

            project.ToDoStates.Clear();
            project.ToDoStates.Add("Planned");
            project.ToDoStates.Add("Backlog");

            project.DoingStates.Clear();
            project.DoingStates.Add("In Progress");

            project.DoneStates.Clear();
            project.DoneStates.Add("Completed");

            return project;
        }

        private static WorkTrackingSystemConnection CreateConnection()
        {
            var apiKey = Environment.GetEnvironmentVariable("LinearAPIKey") ?? throw new NotSupportedException("Can run test only if Environment Variable 'LinearAPIKey' is set!");

            var connection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Linear, Name = "Test Connection" };
            connection.Options.AddRange([
                new WorkTrackingSystemConnectionOption { Key = LinearWorkTrackingOptionNames.ApiKey, Value = apiKey, IsSecret = true },
            ]);

            return connection;
        }

        private static LinearWorkTrackingConnector CreateSubject()
        {
            return new LinearWorkTrackingConnector(Mock.Of<ILogger<LinearWorkTrackingConnector>>(), new FakeCryptoService());
        }
    }
}
