using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Moq;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Platform.DemoData
{
    public class DemoDataServiceTest
    {
        private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        private static readonly string[] OceanExplorerReferenceIds =
        [
            "OE-001", "OE-002", "OE-003", "OE-004", "OE-005", "OE-006", "OE-007",
            "OE-008", "OE-009", "OE-010", "OE-011", "OE-012", "OE-013",
        ];

        private static readonly string[] MilestoneReferenceIds =
        [
            "OE-001", "OE-002", "OE-003", "OE-004", "OE-005", "OE-006",
            "OE-007", "OE-009", "OE-010", "OE-011", "OE-012",
        ];

        private static readonly string[] DemoVoters = ["Jonas Weber", "Mo Okafor", "Ana Lima"];

        private Mock<IUnitReader> unitReaderMock;
        private Mock<IUnitStore> unitStoreMock;
        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<IConnectionStore> connectionStoreMock;
        private Mock<IDeliveryRepository> deliveryRepoMock;
        private Mock<IDeliveryMetricSnapshotRepository> deliveryMetricSnapshotRepoMock;
        private Mock<ISizingLogRepository> sizingLogMock;

        private Mock<IDemoDataFactory> demoDataFactoryMock;

        [SetUp]
        public void SetUp()
        {
            unitReaderMock = new Mock<IUnitReader>();
            unitStoreMock = new Mock<IUnitStore>();
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionStoreMock = new Mock<IConnectionStore>();
            deliveryRepoMock = new Mock<IDeliveryRepository>();
            deliveryMetricSnapshotRepoMock = new Mock<IDeliveryMetricSnapshotRepository>();
            demoDataFactoryMock = new Mock<IDemoDataFactory>();
            sizingLogMock = new Mock<ISizingLogRepository>();

            unitReaderMock.Setup(x => x.AllPortfolios()).Returns(new List<Portfolio>());
            unitReaderMock.Setup(x => x.AllTeams()).Returns(new List<Team>());
            connectionReaderMock.Setup(x => x.All()).Returns(new List<WorkTrackingSystemConnection>());
            deliveryMetricSnapshotRepoMock
                .Setup(x => x.GetOrCreateForDay(It.IsAny<int>(), It.IsAny<DateOnly>()))
                .Returns((int deliveryId, DateOnly day) => new DeliveryMetricSnapshot
                {
                    DeliveryId = deliveryId,
                    RecordedDay = day,
                    RecordedAt = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                });

            demoDataFactoryMock.Setup(x => x.CreateDemoWorkTrackingSystemConnection()).Returns(new WorkTrackingSystemConnection { Id = 18 });
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam(It.IsAny<string>())).Returns(new Team { Id = 86 });
            demoDataFactoryMock.Setup(x => x.CreateDemoProject(It.IsAny<string>())).Returns(new Portfolio { Id = 42, Name = "Projecto" });
        }

        [Test]
        [TestCase("When Will This Be Done?", "One Team, one project with a a set of Epics, and the question: When can we get it?")]
        [TestCase("Too Much WIP", "A team that is super busy, but progress is slow.")]
        [TestCase("Product Launch", "Two teams, one product they work on together. When can we launch?")]
        public void LoadScenarios_ReturnsFreeScenarios(string scenarioName, string description)
        {
            var subject = CreateSubject();

            var scenarios = subject.GetAllScenarios();

            using (Assert.EnterMultipleScope())
            {
                var scenario = scenarios.SingleOrDefault(x => x.Title == scenarioName);
                Assert.That(scenario, Is.Not.Null);
                Assert.That(scenario.Description, Is.EqualTo(description));
                Assert.That(scenario.IsPremium, Is.False);
            }
        }

        [Test]
        public void LoadScenarios_DependenciesScenario_CoversEveryForecastDataState()
        {
            // The scenario carries one team with no throughput at all and one with too little to trust,
            // so its Epics demonstrate the unknown-forecast state (ADR-112) and the insufficient-data
            // signal side by side. Removing either team would quietly take the demo coverage with it.
            var subject = CreateSubject();

            var dependencies = subject.GetAllScenarios().Single(x => x.Title == "Dependencies");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dependencies.Teams, Does.Contain("Team Meridian"));
                Assert.That(dependencies.Teams, Does.Contain("Team Equinox"));
            }
        }

        [Test]
        [TestCase("Flow in Scrum", "A team that is focusing on delivering at the end of their Sprint. What does it do to their flow?")]
        [TestCase("It's Not Always What It Seems", "Two teams that look a certain way on first glance. Explore all Flow Metrics to get a full picture and don't draw conclusions before.")]
        [TestCase("Dependencies", "Epics that wait on other Epics, and Epics several Teams work on. Which dependencies can Lighthouse act on, and which not?")]
        [TestCase("Quarterly Planning", "See how a Quarterly Planning could look like for a Team that uses Monte Carlo Forecasts")]
        public void LoadScenarios_ReturnsPremiumScenarios(string scenarioName, string description)
        {
            var subject = CreateSubject();

            var scenarios = subject.GetAllScenarios();

            using (Assert.EnterMultipleScope())
            {
                var scenario = scenarios.SingleOrDefault(x => x.Title == scenarioName);
                Assert.That(scenario, Is.Not.Null);
                Assert.That(scenario.Description, Is.EqualTo(description));
                Assert.That(scenario.IsPremium, Is.True);
            }
        }

        [Test]
        public async Task LoadScenario_RemovesExistingProjects()
        {
            var projects = new List<Portfolio>
            {
                new Portfolio{ Id = 1 },
                new Portfolio{ Id = 2 },
                new Portfolio{ Id = 3 },
            };

            unitReaderMock.Setup(x => x.AllPortfolios()).Returns(projects);

            var subject = CreateSubject();

            var demoScenario = subject.GetAllScenarios().First();

            await subject.LoadScenarios([demoScenario]);

            foreach (var project in projects)
            {
                unitStoreMock.Verify(x => x.Remove(UnitId.ForPortfolio(project.Id)), Times.Once);
            }

            unitStoreMock.Verify(x => x.Remove(It.IsAny<UnitId>()), Times.Exactly(3));
            unitStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        public async Task LoadScenario_RemovesExistingTeams()
        {
            var teams = new List<Team>
            {
                new Team{ Id = 1 },
                new Team{ Id = 2 },
                new Team{ Id = 3 },
            };

            unitReaderMock.Setup(x => x.AllTeams()).Returns(teams);

            var subject = CreateSubject();

            var demoScenario = subject.GetAllScenarios().First();

            await subject.LoadScenarios([demoScenario]);

            foreach (var team in teams)
            {
                unitStoreMock.Verify(x => x.Remove(UnitId.ForTeam(team.Id)), Times.Once);
            }

            unitStoreMock.Verify(x => x.Remove(It.IsAny<UnitId>()), Times.Exactly(3));
            unitStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        public async Task LoadScenario_RemovesAllWorkTrackingSystemConnections()
        {
            var workTrackingSystemConnections = new List<WorkTrackingSystemConnection>
            {
                new WorkTrackingSystemConnection{ Id = 1 },
                new WorkTrackingSystemConnection{Id = 2},
            };

            connectionReaderMock.Setup(x => x.All()).Returns(workTrackingSystemConnections);

            var subject = CreateSubject();

            var demoScenario = subject.GetAllScenarios().First();

            await subject.LoadScenarios([demoScenario]);

            connectionStoreMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Exactly(2));
            connectionStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        public async Task LoadScenario_AddsDemoDataWorkTrackingConnection()
        {
            var expectedWorkTrackingConnection = new WorkTrackingSystemConnection { Id = 1 };
            demoDataFactoryMock.Setup(x => x.CreateDemoWorkTrackingSystemConnection()).Returns(expectedWorkTrackingConnection);

            var subject = CreateSubject();

            var demoScenario = subject.GetAllScenarios().First();
            await subject.LoadScenarios([demoScenario]);

            connectionStoreMock.Verify(x => x.Add(expectedWorkTrackingConnection));
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Exactly(2));
        }

        [Test]
        public async Task LoadScenario_AddsTeamsForScenarios()
        {
            var demoTeam = new Team { Id = 12 };
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam(It.IsAny<string>())).Returns(demoTeam);

            var expectedWorkTrackingConnection = new WorkTrackingSystemConnection { Id = 1 };
            demoDataFactoryMock.Setup(x => x.CreateDemoWorkTrackingSystemConnection()).Returns(expectedWorkTrackingConnection);

            var subject = CreateSubject();

            var demoScenario = subject.GetAllScenarios().First();
            demoScenario.Projects.Clear();

            await subject.LoadScenarios([demoScenario]);

            unitStoreMock.Verify(x => x.Add(demoTeam), Times.Once);
            unitStoreMock.Verify(x => x.SaveChanges(), Times.Exactly(4));
        }

        [Test]
        public async Task LoadScenario_TwoScenariosWithSameTeam_AddsTeamOnce()
        {
            var demoTeam = new Team { Id = 12 };
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam(It.IsAny<string>())).Returns(demoTeam);

            var expectedWorkTrackingConnection = new WorkTrackingSystemConnection { Id = 1 };
            demoDataFactoryMock.Setup(x => x.CreateDemoWorkTrackingSystemConnection()).Returns(expectedWorkTrackingConnection);

            var subject = CreateSubject();

            var demoScenarios = subject.GetAllScenarios().Take(2).ToArray();
            demoScenarios[0].Teams.Clear();
            demoScenarios[0].Teams.Add("DEMO");
            demoScenarios[1].Teams.Clear();
            demoScenarios[1].Teams.Add("DEMO");

            await subject.LoadScenarios(demoScenarios);

            unitStoreMock.Verify(x => x.Add(demoTeam), Times.Once);
        }

        [Test]
        public async Task LoadScenario_TwoScenariosWithDifferentTeams_AddsTeamOnce()
        {
            var demoTeam = new Team { Id = 12 };
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam(It.IsAny<string>())).Returns(demoTeam);

            var expectedWorkTrackingConnection = new WorkTrackingSystemConnection { Id = 1 };
            demoDataFactoryMock.Setup(x => x.CreateDemoWorkTrackingSystemConnection()).Returns(expectedWorkTrackingConnection);

            var subject = CreateSubject();

            var demoScenarios = subject.GetAllScenarios().Take(2).ToArray();
            demoScenarios[0].Teams.Clear();
            demoScenarios[0].Teams.Add("DEMO");
            demoScenarios[1].Teams.Clear();
            demoScenarios[1].Teams.Add("Hello");
            demoScenarios[1].Teams.Add("DEMO");

            await subject.LoadScenarios(demoScenarios);

            unitStoreMock.Verify(x => x.Add(demoTeam), Times.Exactly(2));
        }

        [Test]
        public async Task LoadScenario_AddsProjectsForScenarios()
        {
            var demoTeam = new Team { Id = 12 };
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam(It.IsAny<string>())).Returns(demoTeam);

            var demoProject = new Portfolio { Id = 1, Name = "Project64" };
            demoDataFactoryMock.Setup(x => x.CreateDemoProject(It.IsAny<string>())).Returns(demoProject);

            var expectedWorkTrackingConnection = new WorkTrackingSystemConnection { Id = 1 };
            demoDataFactoryMock.Setup(x => x.CreateDemoWorkTrackingSystemConnection()).Returns(expectedWorkTrackingConnection);

            var subject = CreateSubject();

            var demoScenario = subject.GetAllScenarios().First();

            await subject.LoadScenarios([demoScenario]);

            unitStoreMock.Verify(x => x.Add(demoProject), Times.Once);
            unitStoreMock.Verify(x => x.SaveChanges(), Times.Exactly(4));
        }

        [Test]
        public async Task LoadScenario_TwoScenariosWithSameProjects_AddsProjectsJustOnce()
        {
            var demoTeam = new Team { Id = 12 };
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam(It.IsAny<string>())).Returns(demoTeam);

            var demoProject = new Portfolio { Id = 1, Name = "Project64" };
            demoDataFactoryMock.Setup(x => x.CreateDemoProject(It.IsAny<string>())).Returns(demoProject);

            var expectedWorkTrackingConnection = new WorkTrackingSystemConnection { Id = 1 };
            demoDataFactoryMock.Setup(x => x.CreateDemoWorkTrackingSystemConnection()).Returns(expectedWorkTrackingConnection);

            var subject = CreateSubject();

            var demoScenarios = subject.GetAllScenarios().Take(2).ToArray();
            demoScenarios[0].Teams.Clear();
            demoScenarios[0].Teams.Add("DEMO");
            demoScenarios[0].Projects.Clear();
            demoScenarios[0].Projects.Add("DEMO PROJECT");
            
            demoScenarios[1].Teams.Clear();
            demoScenarios[1].Teams.Add("DEMO");
            demoScenarios[1].Projects.Clear();
            demoScenarios[1].Projects.Add("DEMO PROJECT");
            demoScenarios[1].Projects.Add("OTHER PROJECT");

            await subject.LoadScenarios(demoScenarios);

            unitStoreMock.Verify(x => x.Add(demoProject), Times.Exactly(2));
        }

        /// <summary>
        /// Bug #5567: 23:30 UTC is already the next day in Zurich. The burnup the demo seeds must
        /// land on the same days the migrated read paths report, otherwise the newest snapshot is
        /// "yesterday" for the first two hours of every instance day.
        /// </summary>
        [Test]
        public async Task LoadScenario_PastInstanceMidnightButBeforeUtcMidnight_SeedsBurnupOnTheInstanceDays()
        {
            var clock = new FakeLighthouseClock(new DateTimeOffset(2026, 3, 10, 23, 30, 0, TimeSpan.Zero), Zurich);

            var apollo = new Portfolio { Id = 7, Name = "Project Apollo" };
            demoDataFactoryMock.Setup(x => x.CreateDemoProject("Project Apollo")).Returns(apollo);

            var recordedDays = new List<DateOnly>();
            deliveryMetricSnapshotRepoMock
                .Setup(x => x.GetOrCreateForDay(It.IsAny<int>(), It.IsAny<DateOnly>()))
                .Returns((int deliveryId, DateOnly day) =>
                {
                    recordedDays.Add(day);
                    return new DeliveryMetricSnapshot { DeliveryId = deliveryId, RecordedDay = day };
                });

            Delivery? seededDelivery = null;
            deliveryRepoMock.Setup(x => x.Add(It.IsAny<Delivery>())).Callback((Delivery delivery) => seededDelivery = delivery);

            var subject = CreateSubject(clock);

            var apolloScenario = subject.GetAllScenarios().Single(scenario => scenario.Title == "When Will This Be Done?");
            await subject.LoadScenarios([apolloScenario]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(seededDelivery, Is.Not.Null);
                Assert.That(seededDelivery.Date, Is.EqualTo(clock.Today.AddDays(14).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)));
                Assert.That(recordedDays.Max(), Is.EqualTo(clock.Today));
                Assert.That(recordedDays.Min(), Is.EqualTo(clock.Today.AddDays(-14)));
            }
        }

        /// <summary>
        /// OE-005 waits on the Deep Water Mineral Survey, which the Milestone deliberately leaves out.
        /// Without a Feature that is waited on from outside the Delivery, the demo data cannot show a
        /// dependency the forecast honoured but the timeline has no bar to draw a line to.
        /// </summary>
        [Test]
        public async Task LoadScenario_Dependencies_MilestoneLeavesOutTheBlockerWithoutABar()
        {
            var delivery = await SeedTheOnlyDeliveryOfScenarioFor("Project Ocean Explorer");

            var selected = ReferenceIdsSelectedBy(delivery, OceanExplorerFeatures());

            Assert.That(selected, Is.EquivalentTo(MilestoneReferenceIds));
        }

        [Test]
        public async Task LoadScenario_WhenWillThisBeDone_BurnupDeliverySelectsEveryFeature()
        {
            var delivery = await SeedTheOnlyDeliveryOfScenarioFor("Project Apollo");

            var selected = ReferenceIdsSelectedBy(delivery, OceanExplorerFeatures());

            Assert.That(selected, Is.EquivalentTo(OceanExplorerReferenceIds));
        }

        private async Task<Delivery> SeedTheOnlyDeliveryOfScenarioFor(string portfolioName)
        {
            var seededDeliveries = new List<Delivery>();
            deliveryRepoMock.Setup(x => x.Add(It.IsAny<Delivery>())).Callback((Delivery delivery) => seededDeliveries.Add(delivery));

            var subject = CreateSubject();
            var scenario = subject.GetAllScenarios().First(s => s.Projects.Contains(portfolioName));
            await subject.LoadScenarios([scenario]);

            return seededDeliveries.Single();
        }

        private static List<string> ReferenceIdsSelectedBy(Delivery delivery, IEnumerable<Feature> features)
        {
            var ruleSet = WorkItemRuleSetJson.Deserialize(delivery.RuleDefinitionJson);
            Assert.That(ruleSet, Is.Not.Null);

            return new RuleEvaluator<Feature>()
                .Match(ruleSet, features, new FeatureFieldProvider())
                .Select(feature => feature.ReferenceId)
                .ToList();
        }

        private static List<Feature> OceanExplorerFeatures()
        {
            return OceanExplorerReferenceIds
                .Select(referenceId => new Feature { ReferenceId = referenceId, Name = $"Ocean Explorer {referenceId}" })
                .ToList();
        }

        [Test]
        [TestCase("GR-059", "Yes:Jonas Weber", "Yes:Mo Okafor")]
        [TestCase("GR-073", "Yes:Jonas Weber", "Yes:Mo Okafor", "YesBut:Ana Lima")]
        [TestCase("GR-054", "No:Ana Lima")]
        public async Task LoadScenarios_Gravity_SeedsSizingVotesFromThreeNamedVoters(string workItemReference, params string[] expectedVotes)
        {
            var clock = new FakeLighthouseClock(new DateTimeOffset(2026, 10, 4, 9, 0, 0, TimeSpan.Zero));
            var gravity = new Team { Id = 51, Name = "Team Gravity", ServiceLevelExpectationProbability = 85, ServiceLevelExpectationRange = 7 };
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam("Team Gravity")).Returns(gravity);

            var appended = new List<SizingLogEntry>();
            sizingLogMock.Setup(x => x.Append(It.IsAny<SizingLogEntry>())).Callback((SizingLogEntry entry) => appended.Add(entry));

            var subject = CreateSubject(clock);
            var dependencies = subject.GetAllScenarios().Single(x => x.Title == "Dependencies");
            await subject.LoadScenarios(dependencies);

            var votesOnWorkItem = appended.Where(entry => entry.WorkItemReferenceId == workItemReference).Select(entry => $"{entry.Answer}:{entry.VoterDisplayName}").ToList();
            var keysPerVoter = appended.GroupBy(entry => entry.VoterDisplayName).ToDictionary(group => group.Key, group => group.Select(entry => entry.VoterKey).Distinct().ToList());
            var now = clock.Now.UtcDateTime;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(votesOnWorkItem, Is.EqualTo(expectedVotes));
                Assert.That(appended, Has.Count.EqualTo(7));
                Assert.That(appended, Has.All.Matches<SizingLogEntry>(entry => entry.TeamId == gravity.Id && entry.Kind == SizingEntryKind.Vote && entry.Channel == SizingChannel.Web));
                Assert.That(appended, Has.All.Matches<SizingLogEntry>(entry => entry.RecordedAt < now && entry.RecordedAt > now.AddDays(-7)));
                Assert.That(appended, Has.All.Matches<SizingLogEntry>(entry => entry.YardstickSource == YardstickSource.Sle && entry.YardstickDays == 7 && entry.YardstickProbability == 85));
                Assert.That(appended.Select(entry => entry.VoterKey), Has.All.Match("^self:[0-9a-f]{64}$"));
                Assert.That(keysPerVoter.Keys, Is.EquivalentTo(DemoVoters));
                Assert.That(keysPerVoter.Values, Has.All.Count.EqualTo(1));
                Assert.That(keysPerVoter.Values.Select(keys => keys[0]).Distinct().Count(), Is.EqualTo(DemoVoters.Length));
            }
        }

        [Test]
        public async Task LoadScenarios_Gravity_AnaLimasYesButOnGr051CarriesItsCondition()
        {
            var gravity = new Team { Id = 51, Name = "Team Gravity", ServiceLevelExpectationProbability = 85, ServiceLevelExpectationRange = 7 };
            demoDataFactoryMock.Setup(x => x.CreateDemoTeam("Team Gravity")).Returns(gravity);

            var appended = new List<SizingLogEntry>();
            sizingLogMock.Setup(x => x.Append(It.IsAny<SizingLogEntry>())).Callback((SizingLogEntry entry) => appended.Add(entry));

            var subject = CreateSubject();
            var dependencies = subject.GetAllScenarios().Single(x => x.Title == "Dependencies");
            await subject.LoadScenarios(dependencies);

            var onGr051 = appended.Where(entry => entry.WorkItemReferenceId == "GR-051").ToList();
            var anaOnGr073 = appended.Single(entry => entry.WorkItemReferenceId == "GR-073" && entry.VoterDisplayName == "Ana Lima");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(onGr051, Has.Count.EqualTo(1));
                Assert.That(onGr051[0].VoterDisplayName, Is.EqualTo("Ana Lima"));
                Assert.That(onGr051[0].VoterKey, Is.EqualTo(anaOnGr073.VoterKey));
                Assert.That(onGr051[0].Answer, Is.EqualTo(SizingAnswer.YesBut));
                Assert.That(onGr051[0].Comment, Is.EqualTo("only if the PDF export moves to its own Work Item"));
                Assert.That(appended.Where(entry => entry.WorkItemReferenceId != "GR-051").Select(entry => entry.Comment), Has.All.Null);
            }
        }

        private DemoDataService CreateSubject(ILighthouseClock? clock = null)
        {
            var instanceClock = clock ?? new FakeLighthouseClock(DateTimeOffset.UtcNow);
            var levels = new DemoKeepsTheLevels();

            return new DemoDataService(
                connectionStoreMock.Object,
                demoDataFactoryMock.Object,
                new DemoScenarios(),
                new DemoDataClearance(unitReaderMock.Object, unitStoreMock.Object, connectionReaderMock.Object, connectionStoreMock.Object, levels),
                new DemoUnits(unitStoreMock.Object, demoDataFactoryMock.Object, Mock.Of<Lighthouse.Backend.Modules.Forecasting.Contracts.ILeafCapacityStore>(), Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IDefaultSizeGuessStore>(), new RefinementSettingsHeldInMemory(), levels),
                new DemoDeliveries(deliveryRepoMock.Object, deliveryMetricSnapshotRepoMock.Object, instanceClock),
                new DemoVotes(sizingLogMock.Object, instanceClock));
        }
    }
}
