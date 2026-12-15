using System.Text.Json;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Models.DemoData;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Platform.DemoData
{
    public class DemoDataService : IDemoDataService
    {
        private const string FeatureNameFieldKey = "feature.name";
        private const string FeatureReferenceIdFieldKey = "feature.referenceid";

        private const string DemoDeliveryPortfolioName = "Project Apollo";
        private const string DemoDeliveryName = "Apollo Release";

        // The Dependencies scenario is the only one where a delivery spans several teams, so it is the
        // only one that shows a delivery date rolled up from more than one of them. One contributing
        // team has no throughput, so the delivery reports "cannot forecast" until that team is dealt with.
        private const string MultiTeamDeliveryPortfolioName = "Project Ocean Explorer";
        private const string MultiTeamDeliveryName = "Ocean Explorer Milestone";
        private const int MultiTeamDeliveryDays = 60;

        // Named by reference id rather than by name so that renaming an Epic in the demo data cannot
        // silently put it back into the delivery.
        private const string MineralSurveyReferenceId = "OE-008";
        private const string CommunicationNetworkReferenceId = "OE-013";

        private const int DemoBurnupDays = 14;

        private static readonly LevelNames TopLevelWords = new("Program", "Programs", "Objective", "Objectives");

        private static readonly int[] SnapshotPercentiles = [50, 70, 85, 95];

        private static readonly int[] BurnupTotalWorkByElapsedDay = [60, 62, 64, 66, 68, 92, 94, 96, 98, 86, 90, 94, 98, 100, 102];
        private static readonly int[] BurnupDoneWorkByElapsedDay = [0, 3, 6, 9, 12, 15, 18, 21, 24, 27, 30, 32, 34, 36, 37];
        private static readonly int[] BurnupEstimatedItemCountByElapsedDay = [22, 21, 20, 19, 18, 28, 27, 26, 25, 16, 18, 20, 22, 24, 25];

        // The three epics' sizes add up to BurnupTotalWorkByElapsedDay for the same day, so the stacked
        // bars top out where the burnup's total line sits. Heat Shield Testing carries the portfolio
        // default size until it is broken down on day 9 and turns out smaller - that is the day-9 dip.
        private const int HeatShieldBreakdownElapsedDay = 9;

        private static readonly int[] CrewLifeSupportSizeByElapsedDay = [20, 21, 22, 23, 24, 40, 41, 42, 43, 43, 45, 47, 49, 50, 51];
        private static readonly int[] OrbitalDockingSizeByElapsedDay = [10, 11, 12, 13, 14, 22, 23, 24, 25, 25, 27, 29, 31, 32, 33];
        private static readonly int[] HeatShieldSizeByElapsedDay = [30, 30, 30, 30, 30, 30, 30, 30, 30, 18, 18, 18, 18, 18, 18];

        private static readonly JsonSerializerOptions WhenDistributionJsonOptions = new();

        private static readonly DemoVoter JonasWeber = new("Jonas Weber", "demo-voter-jonas-weber-00000000000000000000000000000000000000000");
        private static readonly DemoVoter MoOkafor = new("Mo Okafor", "demo-voter-mo-okafor-0000000000000000000000000000000000000000000");
        private static readonly DemoVoter AnaLima = new("Ana Lima", "demo-voter-ana-lima-00000000000000000000000000000000000000000000");

        // GR-059 is one Yes short of Ready, so a demo (and the end-to-end test) can tip it over with a
        // single vote. Votes are listed oldest first, the order they would have been cast in.
        private static readonly DemoSizingVote[] DemoSizingVotes =
        [
            new("GR-059", JonasWeber, SizingAnswer.Yes, 4),
            new("GR-073", JonasWeber, SizingAnswer.Yes, 4),
            new("GR-059", MoOkafor, SizingAnswer.Yes, 3),
            new("GR-073", MoOkafor, SizingAnswer.Yes, 3),
            new("GR-073", AnaLima, SizingAnswer.YesBut, 2),
            new("GR-054", AnaLima, SizingAnswer.No, 2),
            new("GR-051", AnaLima, SizingAnswer.YesBut, 1, "only if the PDF export moves to its own Work Item"),
        ];

        private readonly List<DemoDataScenario> scenarios = [];

        private readonly IUnitReader units;
        private readonly IUnitStore unitStore;
        private readonly IConnectionReader connectionReader;
        private readonly IConnectionStore connectionStore;
        private readonly IDeliveryRepository deliveryRepository;
        private readonly IDeliveryMetricSnapshotRepository deliveryMetricSnapshotRepository;
        private readonly IDemoDataFactory demoDataFactory;
        private readonly ILighthouseClock clock;
        private readonly ISizingLogRepository sizingLog;
        private readonly ILeafCapacityStore leafCapacityStore;
        private readonly IDefaultSizeGuessStore defaultSizeGuessStore;
        private readonly IRefinementSettingsStore refinementSettings;
        private readonly IDemoLevels demoLevels;

#pragma warning disable S107 // Loading demo data writes every store a demo shows - configuration, deliveries with their history, and the sizing log - and those stores share no concept that grouping them would name.
        public DemoDataService(
            IUnitReader units, IUnitStore unitStore, IConnectionReader connectionReader, IConnectionStore connectionStore, IDeliveryRepository deliveryRepository, IDeliveryMetricSnapshotRepository deliveryMetricSnapshotRepository, IDemoDataFactory demoDataFactory, ILighthouseClock clock, ISizingLogRepository sizingLog, ILeafCapacityStore leafCapacityStore, IDefaultSizeGuessStore defaultSizeGuessStore, IRefinementSettingsStore refinementSettings, IDemoLevels demoLevels)
#pragma warning restore S107
        {
            this.units = units;
            this.unitStore = unitStore;
            this.connectionReader = connectionReader;
            this.connectionStore = connectionStore;
            this.deliveryRepository = deliveryRepository;
            this.deliveryMetricSnapshotRepository = deliveryMetricSnapshotRepository;
            this.demoDataFactory = demoDataFactory;
            this.clock = clock;
            this.sizingLog = sizingLog;
            this.leafCapacityStore = leafCapacityStore;
            this.defaultSizeGuessStore = defaultSizeGuessStore;
            this.refinementSettings = refinementSettings;
            this.demoLevels = demoLevels;

            scenarios.AddRange(GetFreeScenarios());
            scenarios.AddRange(GetPremiumScenarios());
        }

        public IEnumerable<DemoDataScenario> GetAllScenarios()
        {
            return scenarios;
        }

        public async Task LoadScenarios(params DemoDataScenario[] scenariosToLoad)
        {
            await ClearExistingData();

            var workTrackingSystemConnection = await AddDemoWorkTrackingSystemConnection();
            var addedTeams = await AddTeamsForScenarios(scenariosToLoad, workTrackingSystemConnection);

            var addedPortfolios = await AddProjectsForSceanrios(scenariosToLoad, workTrackingSystemConnection);
            await AddTopLevelUnitsForScenarios(scenariosToLoad, workTrackingSystemConnection);

            await SeedDemoDeliveryWithBurnup(addedPortfolios);
            await SeedMultiTeamDelivery(addedPortfolios);
            SeedDemoSizingVotes(addedTeams);
        }

        private void SeedDemoSizingVotes(Dictionary<string, Team> addedTeams)
        {
            if (!addedTeams.TryGetValue(DemoTeamNames.OldItems, out var team))
            {
                return;
            }

            // Every demo Team carries an SLE, and a Team's SLE is the yardstick a vote is cast against.
            foreach (var vote in DemoSizingVotes)
            {
                sizingLog.Append(new SizingLogEntry
                {
                    TeamId = team.Id,
                    WorkItemReferenceId = vote.WorkItemReference,
                    Kind = SizingEntryKind.Vote,
                    Answer = vote.Answer,
                    Comment = vote.Comment,
                    VoterKey = SizingLogEntry.SelfDeclaredVoterKeyOf(vote.Voter.BrowserKey),
                    VoterDisplayName = vote.Voter.Name,
                    RecordedAt = clock.Now.UtcDateTime.AddDays(-vote.DaysAgo),
                    Channel = SizingChannel.Web,
                    YardstickDays = team.ServiceLevelExpectationRange,
                    YardstickSource = YardstickSource.Sle,
                    YardstickProbability = team.ServiceLevelExpectationProbability,
                });
            }
        }

        private async Task<IReadOnlyDictionary<string, Portfolio>> AddProjectsForSceanrios(IEnumerable<DemoDataScenario> scenariosToLoad, WorkTrackingSystemConnection workTrackingSystemConnection)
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

        private async Task AddTopLevelUnitsForScenarios(IEnumerable<DemoDataScenario> scenariosToLoad, WorkTrackingSystemConnection workTrackingSystemConnection)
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

        private async Task SeedDemoDeliveryWithBurnup(IReadOnlyDictionary<string, Portfolio> addedPortfolios)
        {
            if (!addedPortfolios.TryGetValue(DemoDeliveryPortfolioName, out var portfolio))
            {
                return;
            }

            var delivery = new Delivery(DemoDeliveryName, clock.TodayAsUtcMidnight.AddDays(DemoBurnupDays), portfolio.Id);
            delivery.SelectFeaturesByRule(BuildAllFeaturesRuleSet());

            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            SeedBurnupSnapshots(delivery.Id);
            await deliveryMetricSnapshotRepository.Save();
        }

        // No burnup snapshots: this delivery exists to show the forecast rollup across teams, and one of
        // its contributing teams cannot be forecast at all, so there is no history worth inventing.
        private async Task SeedMultiTeamDelivery(IReadOnlyDictionary<string, Portfolio> addedPortfolios)
        {
            if (!addedPortfolios.TryGetValue(MultiTeamDeliveryPortfolioName, out var portfolio))
            {
                return;
            }

            var delivery = new Delivery(MultiTeamDeliveryName, clock.TodayAsUtcMidnight.AddDays(MultiTeamDeliveryDays), portfolio.Id);
            delivery.SelectFeaturesByRule(BuildMultiTeamDeliveryRuleSet());

            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();
        }

        private static DeliveryRuleSet BuildAllFeaturesRuleSet()
        {
            return DeliveryRuleSet.Of(WorkItemRuleSet.ModeAnd, [EveryNamedFeature()]);
        }

        // The Deep Water Mineral Survey stays out of this delivery on purpose: another Epic here waits on
        // it, and the forecast honours that wait, so the timeline has to show a dependency whose blocker
        // has no bar to draw a line to. The other exclusion has no dependencies at all, so leaving it out
        // costs nothing and keeps this reading as a selection rather than one Epic surgically removed.
        private static DeliveryRuleSet BuildMultiTeamDeliveryRuleSet()
        {
            return DeliveryRuleSet.Of(WorkItemRuleSet.ModeAnd,
            [
                EveryNamedFeature(),
                Excluding(MineralSurveyReferenceId),
                Excluding(CommunicationNetworkReferenceId),
            ]);
        }

        private static WorkItemRuleCondition EveryNamedFeature()
        {
            return new WorkItemRuleCondition
            {
                FieldKey = FeatureNameFieldKey,
                Operator = RuleOperators.IsNotEmpty,
                Value = string.Empty,
            };
        }

        private static WorkItemRuleCondition Excluding(string referenceId)
        {
            return new WorkItemRuleCondition
            {
                FieldKey = FeatureReferenceIdFieldKey,
                Operator = RuleOperators.NotEquals,
                Value = referenceId,
            };
        }

        private void SeedBurnupSnapshots(int deliveryId)
        {
            const int targetReplanOnElapsedDay = 7;

            var currentTarget = clock.TodayAsUtcMidnight.AddDays(DemoBurnupDays);
            var originalTarget = currentTarget.AddDays(-targetReplanOnElapsedDay);

            for (var daysAgo = DemoBurnupDays; daysAgo >= 0; daysAgo--)
            {
                var recordedDay = clock.Today.AddDays(-daysAgo);
                var recordedAt = InstanceCalendar.AsUtcMidnight(recordedDay);
                var elapsedDays = DemoBurnupDays - daysAgo;
                var totalWork = BurnupTotalWorkByElapsedDay[elapsedDays];
                var doneWork = BurnupDoneWorkByElapsedDay[elapsedDays];

                var snapshot = deliveryMetricSnapshotRepository.GetOrCreateForDay(deliveryId, recordedDay);
                snapshot.TargetDateAtSnapshot = elapsedDays < targetReplanOnElapsedDay ? originalTarget : currentTarget;
                snapshot.TotalWork = totalWork;
                snapshot.DoneWork = doneWork;
                snapshot.RemainingWork = totalWork - doneWork;
                snapshot.EstimatedItemCount = BurnupEstimatedItemCountByElapsedDay[elapsedDays];
                snapshot.LikelihoodPercentage = LikelihoodForElapsedDays(elapsedDays);
                snapshot.WhenDistributionJson = BuildWhenDistributionJson(recordedAt, elapsedDays);
                snapshot.FeatureBreakdownJson = BuildFeatureBreakdownJson(elapsedDays);
            }
        }

        private static string BuildFeatureBreakdownJson(int elapsedDays)
        {
            var progress = (double)elapsedDays / DemoBurnupDays;
            var features = new[]
            {
                BuildFeatureMetric("DEMO-FEAT-1", "Crew Life Support", progress * 130, 65 + (elapsedDays * 2.5), CrewLifeSupportSizeByElapsedDay[elapsedDays], isUsingDefaultSize: false),
                BuildFeatureMetric("DEMO-FEAT-2", "Orbital Docking", progress * 50, 45 - (elapsedDays * 2.5), OrbitalDockingSizeByElapsedDay[elapsedDays], isUsingDefaultSize: false),
                BuildFeatureMetric("DEMO-FEAT-3", "Heat Shield Testing", progress * 60, 50, HeatShieldSizeByElapsedDay[elapsedDays], isUsingDefaultSize: elapsedDays < HeatShieldBreakdownElapsedDay),
            };

            return JsonSerializer.Serialize(features, WhenDistributionJsonOptions);
        }

        private static object BuildFeatureMetric(string referenceId, string name, double completion, double likelihood, int totalItems, bool isUsingDefaultSize) => new
        {
            ReferenceId = referenceId,
            Name = name,
            Completion = Math.Round(Math.Clamp(completion, 0, 100), 1),
            Likelihood = Math.Round(Math.Clamp(likelihood, 0, 100), 1),
            TotalItems = totalItems,
            IsUsingDefaultSize = isUsingDefaultSize,
        };

        private static double LikelihoodForElapsedDays(int elapsedDays)
        {
            const double startingLikelihood = 40d;
            const double dailyGain = 4d;
            var likelihood = startingLikelihood + (dailyGain * elapsedDays);
            return Math.Min(likelihood, 95d);
        }

        private static string BuildWhenDistributionJson(DateTime recordedAt, int elapsedDays)
        {
            var spread = Math.Max(DemoBurnupDays - elapsedDays, 1);
            var medianOffset = Math.Max(DemoBurnupDays - elapsedDays, 0);

            var distribution = SnapshotPercentiles.Select(percentile => new
            {
                Probability = (double)percentile,
                ExpectedDate = recordedAt.AddDays(medianOffset + PercentileOffset(percentile, spread)),
            });

            return JsonSerializer.Serialize(distribution, WhenDistributionJsonOptions);
        }

        private static int PercentileOffset(int percentile, int spread) => percentile switch
        {
            50 => 0,
            70 => spread / 2,
            85 => spread,
            _ => spread * 2,
        };

        private async Task<Dictionary<string, Team>> AddTeamsForScenarios(IEnumerable<DemoDataScenario> scenariosToLoad, WorkTrackingSystemConnection workTrackingSystemConnection)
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

        private async Task<WorkTrackingSystemConnection> AddDemoWorkTrackingSystemConnection()
        {
            var demoWorkTrackingSystemConnection = demoDataFactory.CreateDemoWorkTrackingSystemConnection();
            connectionStore.Add(demoWorkTrackingSystemConnection);

            await connectionStore.SaveChanges();

            return demoWorkTrackingSystemConnection;
        }

        private async Task ClearExistingData()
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

        private List<DemoDataScenario> GetFreeScenarios()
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

        private List<DemoDataScenario> GetPremiumScenarios()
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
            // Portfolios at once - the case ADR-136's move rule needs. Premium is forced, not chosen:
            // PortfolioUpdater refuses to refresh a second Portfolio unlicensed, so a free variant would seed empty.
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

        private sealed record DemoVoter(string Name, string BrowserKey);

        private sealed record DemoSizingVote(string WorkItemReference, DemoVoter Voter, SizingAnswer Answer, int DaysAgo, string? Comment = null);
    }
}
