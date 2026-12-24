using System.Globalization;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Factories
{
    public class DemoDataFactoryTest
    {
        private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        private static readonly DateTimeOffset LateEveningInUtc = new(2026, 3, 10, 23, 30, 0, TimeSpan.Zero);

        private static readonly string[] TheCommunicationsEpic = ["AP-002"];

        private static readonly string[] NavigationAndMining = ["AP-004", "AP-006"];

        private static readonly string[] TheWhaleStudy = ["OE-010"];

        private static readonly string[] TheEcosystemDatabase = ["OE-009"];

        private static readonly string[] TheMineralSurvey = ["OE-008"];

        private static readonly string[] TheMappingInitiative = ["OE-001"];

        private static readonly DayOfWeek[] OnlyThursday = [DayOfWeek.Thursday];

        private static readonly object[] FibonacciPoints = ["1", "2", "3", "5", "8", "13"];

        [Test]
        public void The_demo_connection_has_its_fixed_id_its_name_and_every_setting_the_demo_files_need()
        {
            var subject = CreateSubject();

            var workTrackingSystemConnection = subject.CreateDemoWorkTrackingSystemConnection();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workTrackingSystemConnection.Id, Is.EqualTo(1886));
                Assert.That(workTrackingSystemConnection.Name, Is.EqualTo("Demo Data CSV Connector"));
                Assert.That(workTrackingSystemConnection.WorkTrackingSystem, Is.EqualTo(WorkTrackingSystems.Csv));

                var options = workTrackingSystemConnection.Options;
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.Delimiter, options), Is.EqualTo(","));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.DateTimeFormat, options), Is.EqualTo("yyyy-MM-dd"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.TagSeparator, options), Is.EqualTo("|"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.IdHeader, options), Is.EqualTo("ID"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.NameHeader, options), Is.EqualTo("Name"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.StateHeader, options), Is.EqualTo("State"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.TypeHeader, options), Is.EqualTo("Type"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.ParentReferenceIdHeader, options), Is.EqualTo("Parent"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.StartedDateHeader, options), Is.EqualTo("StartedDate"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.ClosedDateHeader, options), Is.EqualTo("ClosedDate"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.TagsHeader, options), Is.EqualTo("Tags"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.StateEnteredDateHeader, options), Is.EqualTo("StateEnteredDate"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.DependsOnHeader, options), Is.EqualTo("DependsOn"));
                Assert.That(GetWorkTrackingSystemOptionValue(CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo, options), Is.EqualTo("True"));
            }
        }

        [Test]
        [TestCase("Team Equinox")]
        [TestCase("Team Gravity")]
        [TestCase("Team Lightspeed")]
        [TestCase("Team Meridian")]
        [TestCase("Team Pulsar")]
        [TestCase("Team Voyager")]
        [TestCase("Team Zenith")]
        public void CreateDemoTeam_CreatesTeamWithCorrectSettings(string teamName)
        {
            var subject = CreateSubject();

            var demoTeam = subject.CreateDemoTeam(teamName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(demoTeam.Name, Is.EqualTo(teamName));

                Assert.That(demoTeam.ToDoStates, Has.Count.EqualTo(1));
                Assert.That(demoTeam.ToDoStates, Contains.Item("Backlog"));

                Assert.That(demoTeam.DoingStates, Has.Count.EqualTo(5));
                Assert.That(demoTeam.DoingStates, Contains.Item("Next"));
                Assert.That(demoTeam.DoingStates, Contains.Item("Analysing"));
                Assert.That(demoTeam.DoingStates, Contains.Item("Implementation"));
                Assert.That(demoTeam.DoingStates, Contains.Item("Waiting for Verification"));
                Assert.That(demoTeam.DoingStates, Contains.Item("Verification"));

                Assert.That(demoTeam.DoneStates, Has.Count.EqualTo(1));
                Assert.That(demoTeam.DoneStates, Contains.Item("Done"));

                Assert.That(demoTeam.WorkItemTypes, Has.Count.EqualTo(2));
                Assert.That(demoTeam.WorkItemTypes, Contains.Item("User Story"));
                Assert.That(demoTeam.WorkItemTypes, Contains.Item("Bug"));

                Assert.That(demoTeam.BlockedRuleSetJson, Does.Contain("workitem.tags"));

                // A published target, so the demo shows everything that depends on one: the SLE
                // line, the risk column, the at-risk count and the chart's risk background. Without
                // it a whole feature is invisible to anyone evaluating Lighthouse.
                Assert.That(demoTeam.ServiceLevelExpectationProbability, Is.EqualTo(85));
                Assert.That(demoTeam.ServiceLevelExpectationRange, Is.EqualTo(7));
                Assert.That(demoTeam.BlockedRuleSetJson, Does.Contain("Blocked"));
                Assert.That(demoTeam.BlockedStalenessThresholdDays, Is.EqualTo(5));

                Assert.That(demoTeam.DataRetrievalValue, Is.Not.Empty);
                Assert.That(demoTeam.DataRetrievalValue, Does.Not.Contain("{"));
                Assert.That(demoTeam.DataRetrievalValue, Does.Not.Contain("}"));
            }
        }

        [Test]
        public void CreateDemoTeam_GoodThroughputTeam_EstimatesInStoryPointsFromTheDemoConnection()
        {
            var subject = CreateSubject();

            var connection = subject.CreateDemoWorkTrackingSystemConnection();
            var zenith = subject.CreateDemoTeam(DemoTeamNames.GoodThroughput);

            var storyPoints = connection.AdditionalFieldDefinitions.SingleOrDefault(field => field.Reference == "Story Points");
            Assert.That(storyPoints, Is.Not.Null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(storyPoints!.DisplayName, Is.EqualTo("Story Points"));
                Assert.That(zenith.OnAConnectionWithoutDefaults().EstimationAdditionalFieldDefinitionId, Is.EqualTo(storyPoints.Id));
                Assert.That(zenith.OnAConnectionWithoutDefaults().EstimationUnit, Is.EqualTo("Story Points"));
                Assert.That(zenith.OnAConnectionWithoutDefaults().UseNonNumericEstimation, Is.False);
                Assert.That(StoryPointsOf(zenith.DataRetrievalValue), Has.All.AnyOf(FibonacciPoints));
            }
        }

        [Test]
        [TestCase("Team Equinox")]
        [TestCase("Team Gravity")]
        [TestCase("Team Lightspeed")]
        [TestCase("Team Meridian")]
        [TestCase("Team Pulsar")]
        [TestCase("Team Voyager")]
        public void CreateDemoTeam_EveryTeamButZenith_HasNoEstimationField(string teamName)
        {
            var demoTeam = CreateSubject().CreateDemoTeam(teamName);

            Assert.That(demoTeam.OnAConnectionWithoutDefaults().EstimationAdditionalFieldDefinitionId, Is.Null);
        }

        private static List<string> StoryPointsOf(string csvContent)
        {
            var lines = csvContent.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var column = Array.IndexOf(lines[0].Split(','), "Story Points");
            Assert.That(column, Is.Not.Negative, "the CSV has no Story Points column");

            return [.. lines.Skip(1).Select(line => line.Split(',')[column])];
        }

        [Test]
        [TestCase("Team Equinox", new string[0])]
        [TestCase("Team Gravity", new[] { "Backlog", "Analysing", "Next" })]
        [TestCase("Team Lightspeed", new string[0])]
        [TestCase("Team Meridian", new string[0])]
        [TestCase("Team Pulsar", new string[0])]
        [TestCase("Team Voyager", new string[0])]
        [TestCase("Team Zenith", new string[0])]
        public void CreateDemoTeam_RefinementStates_OnlyTeamGravityShipsWithBacklogAnalysingNext(string teamName, string[] expectedRefinementStates)
        {
            var subject = CreateSubject();

            var refinementStates = subject.CreateDemoRefinementSettings(teamName)?.States.Select(s => s.State) ?? [];
            Assert.That(refinementStates, Is.EqualTo(expectedRefinementStates));
        }

        [Test]
        public void CreateDemoTeam_Gravity_RefinesOnThursdaysEveryWeek()
        {
            var subject = CreateSubject();

            var cadence = subject.CreateDemoRefinementSettings("Team Gravity")?.Cadence;

            Assert.That(cadence, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cadence!.Weekdays, Is.EqualTo(OnlyThursday));
                Assert.That(cadence.IntervalWeeks, Is.EqualTo(1));
                Assert.That(cadence.AnchorWeek, Is.Null);
            }
        }

        [Test]
        [TestCase("Team Equinox")]
        [TestCase("Team Lightspeed")]
        [TestCase("Team Meridian")]
        [TestCase("Team Pulsar")]
        [TestCase("Team Voyager")]
        [TestCase("Team Zenith")]
        public void CreateDemoTeam_EveryTeamButGravity_HasNoRefinementCadence(string teamName)
        {
            var subject = CreateSubject();

            Assert.That(subject.CreateDemoRefinementSettings(teamName)?.Cadence, Is.Null);
        }

        [Test]
        [TestCase("Team Equinox")]
        [TestCase("Team Gravity")]
        [TestCase("Team Lightspeed")]
        [TestCase("Team Meridian")]
        [TestCase("Team Pulsar")]
        [TestCase("Team Voyager")]
        [TestCase("Team Zenith")]
        public void CreateDemoTeam_NoTeamCarriesStageRules(string teamName)
        {
            var subject = CreateSubject();

            var stageRules = subject.CreateDemoRefinementSettings(teamName)?.StageRules;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stageRules?.Ready, Is.Null);
                Assert.That(stageRules?.BeingRefined, Is.Null);
            }
        }

        [Test]
        [TestCase("Project Apollo")]
        [TestCase("Project NeuroLink City")]
        [TestCase("Project Ocean Explorer")]
        [TestCase("Project Orion")]
        public void CreateDemoProject_CreatesProjectWithCorrectSettings(string projectName)
        {
            var subject = CreateSubject();

            var demoProject = subject.CreateDemoProject(projectName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(demoProject.Name, Is.EqualTo(projectName));

                Assert.That(demoProject.ToDoStates, Has.Count.EqualTo(1));
                Assert.That(demoProject.ToDoStates, Contains.Item("Backlog"));

                Assert.That(demoProject.DoingStates, Has.Count.EqualTo(5));
                Assert.That(demoProject.DoingStates, Contains.Item("Next"));
                Assert.That(demoProject.DoingStates, Contains.Item("Analysing"));
                Assert.That(demoProject.DoingStates, Contains.Item("Implementation"));
                Assert.That(demoProject.DoingStates, Contains.Item("Waiting for Verification"));
                Assert.That(demoProject.DoingStates, Contains.Item("Verification"));

                Assert.That(demoProject.DoneStates, Has.Count.EqualTo(1));
                Assert.That(demoProject.DoneStates, Contains.Item("Done"));

                Assert.That(demoProject.WorkItemTypes, Has.Count.EqualTo(1));
                Assert.That(demoProject.WorkItemTypes, Contains.Item("Epic"));

                Assert.That(demoProject.BlockedRuleSetJson, Does.Contain("feature.tags"));
                Assert.That(demoProject.BlockedRuleSetJson, Does.Contain("Blocked"));
                Assert.That(demoProject.BlockedStalenessThresholdDays, Is.EqualTo(5));

                Assert.That(demoProject.DataRetrievalValue, Is.Not.Empty);
                Assert.That(demoProject.DataRetrievalValue, Does.Not.Contain("{"));
                Assert.That(demoProject.DataRetrievalValue, Does.Not.Contain("}"));
            }
        }

        [Test]
        [TestCase("Project Apollo")]
        [TestCase("Project Orion")]
        [TestCase("Project Ocean Explorer")]
        [TestCase("Project NeuroLink City")]
        [TestCase("Project Altobelli")]
        public void A_demo_Portfolio_starts_with_default_Feature_sizing_off(string projectName)
        {
            var demoProject = CreateSubject().CreateDemoProject(projectName);

            Assert.That(demoProject.InfersDefaultFeatureSize, Is.False,
                $"Demo Portfolio {projectName} should start with default Feature sizing off, because demo data starts like any new Portfolio and Features without child Work Items count as 0. Switch it on only where a demo must show the Default Feature Size.");
        }

        [Test]
        public async Task CreateDemoProject_EpicForecast_WaitsOnWhatTheScenarioIsMeantToShow()
        {
            var dependencies = await DependenciesOfDemoPortfolio(DemoProjectNames.EpicForecast);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dependencies["AP-004"], Is.EqualTo(TheCommunicationsEpic));
                Assert.That(dependencies["AP-005"], Is.EqualTo(NavigationAndMining));
                Assert.That(dependencies["AP-006"], Is.Empty);
            }
        }

        /// <summary>
        /// The scenario named after dependencies is the one that has to carry the awkward ones, so this
        /// pins the three a reader is meant to meet there: a circle, a blocker ranked below the Feature
        /// waiting on it, and one shared with a team that has closed nothing.
        /// </summary>
        [Test]
        public async Task CreateDemoProject_ProjectWithDependencies_CarriesOneOfEachAwkwardKind()
        {
            var dependencies = await DependenciesOfDemoPortfolio(DemoProjectNames.ProjectWithDependencies);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dependencies["OE-009"], Is.EqualTo(TheWhaleStudy));
                Assert.That(dependencies["OE-010"], Is.EqualTo(TheEcosystemDatabase));
                Assert.That(dependencies["OE-005"], Is.EqualTo(TheMineralSurvey));
                Assert.That(dependencies["OE-004"], Is.EqualTo(TheMappingInitiative));
            }
        }

        private static async Task<Dictionary<string, string[]>> DependenciesOfDemoPortfolio(string portfolioName)
        {
            var subject = CreateSubject();

            var portfolio = subject.CreateDemoProject(portfolioName);
            portfolio.StoredOn = subject.CreateDemoWorkTrackingSystemConnection();

            var connector = new CsvWorkTrackingConnector(Mock.Of<ILogger<CsvWorkTrackingConnector>>());
            var features = await connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None);

            return features.ToDictionary(
                feature => feature.ReferenceId,
                feature => feature.DependsOnReferences.Select(reference => reference.ReferenceId).ToArray());
        }

        [Test]
        public void CreateDemoTeam_GoodThroughputTeam_NeverCompletesWorkOnWeekends()
        {
            var subject = CreateSubject();

            var demoTeam = subject.CreateDemoTeam(DemoTeamNames.GoodThroughput);

            var completedDates = ParseColumnDates(demoTeam.DataRetrievalValue, columnIndex: 6);
            Assert.That(completedDates, Is.Not.Empty);
            Assert.That(completedDates, Has.None.Matches<DateTime>(IsWeekend));
        }

        [Test]
        public void CreateDemoTeam_GoodThroughputTeam_HoldsAClosedWorkItemMoreThanFiveTimesItsOwnMedianCycleTime()
        {
            var subject = CreateSubject();

            var demoTeam = subject.CreateDemoTeam(DemoTeamNames.GoodThroughput);

            var closed = demoTeam.DataRetrievalValue
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Skip(1)
                .Select(line => line.Split(','))
                .Where(cells => cells.Length > 6 && cells[5].Length > 0 && cells[6].Length > 0)
                .Select(cells => (
                    Id: cells[0],
                    CycleTime: (DateTime.ParseExact(cells[6], "yyyy-MM-dd", CultureInfo.InvariantCulture)
                        - DateTime.ParseExact(cells[5], "yyyy-MM-dd", CultureInfo.InvariantCulture)).Days + 1))
                .ToList();
            var sorted = closed.Select(item => item.CycleTime).Order().ToList();
            var median = sorted[Math.Clamp((int)Math.Floor(0.5 * sorted.Count) - 1, 0, sorted.Count - 1)];

            var outliers = closed.Where(item => item.CycleTime > 5 * median).Select(item => item.Id).ToList();

            Assert.That(outliers, Does.Contain("TZ-301"));
        }

        /// <summary>
        /// 23:30 UTC is already the next day in Zurich, so the UTC day and the instance
        /// day disagree - and every migrated read path reports the instance day.
        /// </summary>
        [Test]
        [TestCase("Team Zenith")]
        [TestCase("Team Gravity")]
        public void CreateDemoTeam_PastInstanceMidnightButBeforeUtcMidnight_AnchorsRelativeDatesOnTheInstanceDay(string teamName)
        {
            var clock = new FakeLighthouseClock(LateEveningInUtc, Zurich);

            var demoTeam = CreateSubject(clock).CreateDemoTeam(teamName);

            Assert.That(LatestDate(demoTeam.DataRetrievalValue), Is.EqualTo(clock.Today));
        }

        [Test]
        public void CreateDemoProject_PastInstanceMidnightButBeforeUtcMidnight_AnchorsRelativeDatesOnTheInstanceDay()
        {
            var clock = new FakeLighthouseClock(LateEveningInUtc, Zurich);

            var demoProject = CreateSubject(clock).CreateDemoProject(DemoProjectNames.NewProductInitiative);

            Assert.That(LatestDate(demoProject.DataRetrievalValue), Is.EqualTo(clock.Today));
        }

        [Test]
        public void CreateDemoTeam_InstanceZoneAheadOfUtc_AnchorsADayLaterThanAUtcInstance()
        {
            var zurichTeam = CreateSubject(new FakeLighthouseClock(LateEveningInUtc, Zurich)).CreateDemoTeam(DemoTeamNames.GoodThroughput);
            var utcTeam = CreateSubject(new FakeLighthouseClock(LateEveningInUtc)).CreateDemoTeam(DemoTeamNames.GoodThroughput);

            Assert.That(LatestDate(zurichTeam.DataRetrievalValue), Is.EqualTo(LatestDate(utcTeam.DataRetrievalValue).AddDays(1)));
        }

        private static bool IsWeekend(DateTime date)
        {
            return date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        }

        private static DateOnly LatestDate(string csvContent)
        {
            var dates = csvContent
                .Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(TryParseDate)
                .Where(date => date.HasValue)
                .Select(date => date!.Value)
                .ToList();

            Assert.That(dates, Is.Not.Empty);

            return dates.Max();
        }

        private static DateOnly? TryParseDate(string cell)
        {
            return DateOnly.TryParseExact(cell, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : null;
        }

        private static List<DateTime> ParseColumnDates(string csvContent, int columnIndex)
        {
            return csvContent
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Skip(1)
                .Select(line => line.Split(','))
                .Where(cells => cells.Length > columnIndex && !string.IsNullOrWhiteSpace(cells[columnIndex]))
                .Select(cells => DateTime.ParseExact(cells[columnIndex], "yyyy-MM-dd", CultureInfo.InvariantCulture))
                .ToList();
        }

        private string GetWorkTrackingSystemOptionValue(string optionName, IEnumerable<WorkTrackingSystemConnectionOption> options)
        {
            return options.Single(o => o.Key == optionName).Value;
        }

        private static DemoDataFactory CreateSubject(ILighthouseClock? clock = null)
        {
            return new DemoDataFactory(
                new WorkTrackingSystemFactory(Mock.Of<ILogger<WorkTrackingSystemFactory>>()),
                clock ?? new FakeLighthouseClock(DateTimeOffset.UtcNow));
        }
    }
}
