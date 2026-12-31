using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class FeatureDtoTest
    {
        private const int WorkingDaysToCompletion = 10;

        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        private Team ATeam(int id, string name)
        {
            var team = new Team { Id = id, Name = name };
            teamsOfTheTest.Add(team);
            return team;
        }

        private static readonly string[] AlphaThenZulu = ["Alpha", "Zulu"];
        private static readonly int[] TheUsualPercentiles = [50, 70, 85, 95];
        private static readonly (int, string)[] OnlyTheReadable = [(2, "Readable")];
        private static readonly int[] BothPortfolioIds = [1, 2];

        private static DateTime Today => TestToday.AmbientAsUtcMidnight;

        [Test]
        public void CreateFeatureDto_GivenForecastCreationTime_ReturnsDateAsUTC()
        {
            var forecastCreationTime = TestToday.FrozenNow.DateTime;

            var forecast = new WhenForecast()
            {
                CreationTime = forecastCreationTime
            };

            var feature = new Feature();
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion(new List<WhenForecast> { forecast });

            var subject = CreateSubject(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.LastUpdated, Is.EqualTo(forecastCreationTime));
                Assert.That(subject.LastUpdated.Kind, Is.EqualTo(DateTimeKind.Utc));
            };
        }

        [Test]
        public void CreateFeatureDto_FeatureWithFutureBlackoutDays_ForecastPercentileDateStepsOverTheSpan()
        {
            var feature = ForecastedFeature();
            var blackoutPeriods = new[]
            {
                new BlackoutPeriod(DateOnly.FromDateTime(Today.AddDays(3)), DateOnly.FromDateTime(Today.AddDays(4)), string.Empty),
            };

            var subject = new FeatureDto(feature, ForecastsArrangedForTheFeatures.Of(feature), TestToday.Clock, blackoutPeriods, false, null, OpenToTheReader.Teams(teamsOfTheTest));

            var expectedDate = subject.Forecasts.Single(f => f.Probability == 85).ExpectedDate;
            Assert.That(expectedDate, Is.EqualTo(Today.AddDays(12)));
        }

        [Test]
        public void CreateFeatureDto_FeatureWithNoBlackoutPeriods_ForecastPercentileDateUnchanged()
        {
            var feature = ForecastedFeature();

            var subject = new FeatureDto(feature, ForecastsArrangedForTheFeatures.Of(feature), TestToday.Clock, Array.Empty<BlackoutPeriod>(), false, null, OpenToTheReader.Teams(teamsOfTheTest));

            Assert.That(subject.NamedCycleTimes, Is.Empty);

            var expectedDate = subject.Forecasts.Single(f => f.Probability == 85).ExpectedDate;
            Assert.That(expectedDate, Is.EqualTo(Today.AddDays(WorkingDaysToCompletion)));
        }

        private static Feature ForecastedFeature()
        {
            var feature = new Feature();
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([DeterministicForecast(WorkingDaysToCompletion)]);
            return feature;
        }

        private static WhenForecast DeterministicForecast(int workingDays)
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[workingDays] = 100;
            return new WhenForecast(simulation, TestToday.FrozenNow.UtcDateTime) { HasSufficientData = true };
        }

        [Test]
        public void TheFeaturePayloadAndTheListRow_ReportEachTeamsRemainingAndTotalWork()
        {
            var feature = new Feature();
            feature.AddOrUpdateWorkForTeam(ATeam(1, "Alpha"), 3, 5);
            feature.AddOrUpdateWorkForTeam(ATeam(2, "Zulu"), 2, 2);

            var (full, row) = BothDtosFor(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(full.RemainingWork, Is.EqualTo(new Dictionary<int, int> { [1] = 3, [2] = 2 }));
                Assert.That(full.TotalWork, Is.EqualTo(new Dictionary<int, int> { [1] = 5, [2] = 2 }));
                Assert.That(row.RemainingWork, Is.EqualTo(new Dictionary<int, int> { [1] = 3, [2] = 2 }));
                Assert.That(row.TotalWork, Is.EqualTo(new Dictionary<int, int> { [1] = 5, [2] = 2 }));
            }
        }

        [Test]
        public void TheFeaturePayloadAndTheListRow_NameTheTeamsThatCannotBeForecastInAlphabeticalOrderAndShowNoForecast()
        {
            var feature = new Feature();
            feature.AddOrUpdateWorkForTeam(ATeam(2, "Zulu"), 3, 3);
            feature.AddOrUpdateWorkForTeam(ATeam(1, "Alpha"), 3, 3);

            var (full, row) = BothDtosFor(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(full.TeamsWithoutForecast, Is.EqualTo(AlphaThenZulu));
                Assert.That(row.TeamsWithoutForecast, Is.EqualTo(AlphaThenZulu));
                Assert.That(full.Forecasts, Is.Empty);
                Assert.That(row.Forecasts, Is.Empty);
            }
        }

        [Test]
        public void TheListRow_OfAForecastableFeature_ReportsTheUsualFourPercentiles()
        {
            var (full, row) = BothDtosFor(ForecastedFeature());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(full.Forecasts.Select(forecast => forecast.Probability), Is.EqualTo(TheUsualPercentiles));
                Assert.That(row.Forecasts.Select(forecast => forecast.Probability), Is.EqualTo(TheUsualPercentiles));
            }
        }

        [Test]
        public void TheListRow_GivenForecastCreationTime_ReturnsDateAsUTC()
        {
            var forecastCreationTime = TestToday.FrozenNow.DateTime;
            var feature = new Feature();
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion(new List<WhenForecast> { new() { CreationTime = forecastCreationTime } });

            var (_, row) = BothDtosFor(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.LastUpdated, Is.EqualTo(forecastCreationTime));
                Assert.That(row.LastUpdated.Kind, Is.EqualTo(DateTimeKind.Utc));
            }
        }

        [Test]
        public void TheFeaturePayloadAndTheListRow_ListOnlyThePortfoliosTheCallerMayRead()
        {
            var feature = new Feature();
            feature.UpperUnits.Add(new Portfolio { Id = 1, Name = "Hidden" });
            feature.UpperUnits.Add(new Portfolio { Id = 2, Name = "Readable" });

            var (full, row) = BothDtosFor(feature, new HashSet<int> { 2 });
            var (forAReaderOfBoth, _) = BothDtosFor(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(full.Projects.Select(project => (project.Id, project.Name)), Is.EqualTo(OnlyTheReadable));
                Assert.That(row.Projects.Select(project => (project.Id, project.Name)), Is.EqualTo(OnlyTheReadable));
                Assert.That(forAReaderOfBoth.Projects.Select(project => project.Id), Is.EqualTo(BothPortfolioIds));
            }
        }

        /// <summary>Both units read the item with their query. Only one of them holds it.</summary>
        [Test]
        public void An_item_names_the_level_of_the_unit_that_holds_it_and_not_of_one_that_only_claims_it()
        {
            var claimed = AnItemClaimedOnLevel(2);

            Assert.That(CreateSubject(claimed).Level, Is.Null, "Nobody holds it yet.");

            claimed.IsHeldNowBy(AnUpperUnitOnLevel(4));

            Assert.That(CreateSubject(claimed).Level, Is.EqualTo(4));
        }

        private static Feature AnItemClaimedOnLevel(int level)
        {
            var item = new Feature();
            item.IsHeldBy(AnUpperUnitOnLevel(level));
            return item;
        }

        private static Portfolio AnUpperUnitOnLevel(int level)
        {
            var upperUnit = new Portfolio { Id = 10 + level, Name = $"Unit on level {level}" };
            upperUnit.PlaceOnUpperLevel(LevelId.FromNumber(level));
            return upperUnit;
        }

        private (FeatureDto Full, FeatureListRowDto Row) BothDtosFor(Feature feature, IEnumerable<int>? readableUpperUnitIds = null)
        {
            var openToReader = OpenToTheReader.Teams(teamsOfTheTest, readableUpperUnitIds ?? feature.UpperUnits.Select(portfolio => portfolio.Id));
            return (
                new FeatureDto(feature, ForecastsArrangedForTheFeatures.Of(feature), TestToday.Clock, [], false, null, openToReader),
                new FeatureListRowDto(feature, ForecastsArrangedForTheFeatures.Of(feature), TestToday.Clock, [], false, openToReader));
        }

        private FeatureDto CreateSubject(Feature feature)
        {
            return new FeatureDto(feature, ForecastsArrangedForTheFeatures.Of(feature), TestToday.Clock, Array.Empty<BlackoutPeriod>(), false, null, OpenToTheReader.Teams(teamsOfTheTest));
        }
    }
}
