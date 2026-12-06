using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Tests.Models
{
    /// <summary>
    /// When a Feature says work on it begins, and where it says that answer came from.
    ///
    /// The provenance is the point. A screen or a write-back resolver that worked it out from the
    /// absence of percentiles would be deciding the same question separately, and "already started" and
    /// "cannot be forecast" both look like no percentiles from the outside.
    /// </summary>
    [TestFixture]
    [Category("epic-6033-forecasted-start-dates")]
    [Category("slice-01")]
    public class FeatureWhenWorkBeginsTest
    {
        private static readonly DateTime TheDayWorkBegan = new(2026, 9, 14, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TheDayTheFeatureWasCreated = new(2026, 8, 3, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void AFeatureInFlight_ReportsTheDayItActuallyStarted()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.Doing;
            feature.StartedDate = TheDayWorkBegan;

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Observed));
                Assert.That(start.ObservedDate, Is.EqualTo(TheDayWorkBegan));
                Assert.That(start.Forecast, Is.Null, "a forecast beside a fact is a second opinion about a settled question");
            }
        }

        [Test]
        public void AFeatureInFlightThatCarriesBothDates_ReportsTheStartedDateNotTheCreatedOne()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.Doing;
            feature.StartedDate = TheDayWorkBegan;
            feature.CreatedDate = TheDayTheFeatureWasCreated;

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            Assert.That(start.ObservedDate, Is.EqualTo(TheDayWorkBegan));
        }

        /// <summary>
        /// The state settles whether work has begun; the dates only supply the value. Several connectors
        /// legitimately report a Feature as in progress without ever saying when - a blank started-date
        /// cell in a CSV, an unset start date on a Linear project - and a prediction of when work will
        /// start is simply false about a Feature somebody is already working on. The day the Feature was
        /// created stands in: it is the same second-best evidence the Feature's age and cycle time are
        /// already measured from, so the two cannot end up disagreeing about one Feature.
        /// </summary>
        [Test]
        public void AFeatureInFlightWithNoStartedDate_FallsBackOnTheDayItWasCreated()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.Doing;
            feature.StartedDate = null;
            feature.CreatedDate = TheDayTheFeatureWasCreated;

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Observed));
                Assert.That(start.ObservedDate, Is.EqualTo(TheDayTheFeatureWasCreated));
                Assert.That(start.Forecast, Is.Null);
            }
        }

        /// <summary>
        /// A finished Feature began at some point, and the day it did is the most certain date it carries.
        /// The simulation still records a start for it whenever it has children nobody has closed, so a
        /// prediction really is sitting there beside the fact - and it has to lose.
        /// </summary>
        [Test]
        public void AFinishedFeature_ReportsTheDayItActuallyStarted()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.Done;
            feature.StartedDate = TheDayWorkBegan;

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.StartRowsOf(feature), Has.Count.EqualTo(1), "a prediction survived the run and was available");
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Observed));
                Assert.That(start.ObservedDate, Is.EqualTo(TheDayWorkBegan));
                Assert.That(start.Forecast, Is.Null);
            }
        }

        /// <summary>
        /// Finished, with nobody having recorded the day it began. A predicted start for work that is
        /// already over reads as a date still to come on every screen that draws it, so the day the
        /// Feature was created stands in instead: late by however long the work sat waiting, but never
        /// in the future, which is the error that matters here.
        /// </summary>
        [Test]
        public void AFinishedFeatureWithNoStartedDate_FallsBackOnTheDayItWasCreated()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.Done;
            feature.StartedDate = null;
            feature.CreatedDate = TheDayTheFeatureWasCreated;

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Observed));
                Assert.That(start.ObservedDate, Is.EqualTo(TheDayTheFeatureWasCreated));
                Assert.That(start.Forecast, Is.Null);
            }
        }

        /// <summary>
        /// Neither date. Rare, since a work tracking system that reports no creation date is unusual, but
        /// it is the one case left where a Feature somebody has started genuinely has nothing to say - and
        /// a prediction of a start that has already happened is still the wrong thing to say instead.
        /// </summary>
        [Test]
        public void AStartedFeatureWithNeitherDate_HasNothingToReportRatherThanAForecast()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.Doing;
            feature.StartedDate = null;
            feature.CreatedDate = null;

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.StartRowsOf(feature).Single().TotalTrials, Is.EqualTo(10), "a prediction was available to fall through to");
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Unknown));
                Assert.That(start.ObservedDate, Is.Null);
                Assert.That(start.Forecast, Is.Null);
            }
        }

        /// <summary>
        /// A started date on a Feature nobody has started yet is history, not a start: work item sync
        /// carries one on Features that were begun and put back down.
        /// </summary>
        [Test]
        public void AFeatureNotInFlight_IsForecastEvenIfItCarriesAStartedDate()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.ToDo;
            feature.StartedDate = TheDayWorkBegan;

            Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature).Source, Is.EqualTo(StartDateSource.Forecast));
        }

        /// <summary>
        /// Unknown is what a Feature's state category is before anything sets it, what any state the user
        /// has not mapped becomes, and what a Linear initiative parent keeps. None of those mean work has
        /// begun, so it is treated like not-yet-started and still gets a forecast - on purpose, and even
        /// when a started date happens to be sitting on it.
        /// </summary>
        [Test]
        public void AFeatureInAStateNobodyMapped_StillReportsTheForecast()
        {
            var feature = AForecastableFeature();
            feature.StateCategory = StateCategories.Unknown;
            feature.StartedDate = TheDayWorkBegan;

            Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature).Source, Is.EqualTo(StartDateSource.Forecast));
        }

        [Test]
        public void AFeatureNobodyHasStarted_ReportsWhatTheSimulationExpects()
        {
            var feature = AForecastableFeature();

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Forecast));
                Assert.That(start.ObservedDate, Is.Null);
                Assert.That(start.Forecast!.GetProbability(85), Is.EqualTo(4));
            }
        }

        [Test]
        public void AFeatureThatCannotBeForecast_SaysSoRatherThanSayingNothing()
        {
            var team = new Team { Id = 1, Name = "Team" };
            var feature = new Feature(team, 5);

            var start = ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).CanBeForecast(feature.FeatureWork), Is.False);
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Unknown));
                Assert.That(start.Forecast, Is.Null);
            }
        }

        /// <summary>
        /// The run still records a start for a Feature it cannot honestly forecast, because the teams it
        /// *can* forecast take part as usual - so the distribution is there, and it is a real one. It
        /// must still not be reported.
        ///
        /// A Feature reports no dates at all when any contributing team cannot be forecast, rather than
        /// dates built from the teams that could, because a partial answer in the shape of a whole one is
        /// read as a whole one. The start side inherits that rule; this is the case where inheriting it
        /// costs something, and therefore the case where forgetting to would not show.
        /// </summary>
        [Test]
        public void AFeatureThatCannotBeForecast_SaysSoEvenWhenTheRunDidRecordAStartForIt()
        {
            var measured = new Team { Id = 1, Name = "Measured" };
            var silent = new Team { Id = 2, Name = "Never delivered" };

            var feature = new Feature([(measured, 5, 5), (silent, 3, 3)]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([AsJustForecast(measured, 10)]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int> { [4] = 10 }, null, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).CanBeForecast(feature.FeatureWork), Is.False, "one of its teams has no measured delivery");
                Assert.That(ForecastsArrangedForTheFeatures.StartRowsOf(feature).Single().TotalTrials, Is.EqualTo(10), "yet a start was recorded");
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature).Source, Is.EqualTo(StartDateSource.Unknown));
            }
        }

        /// <summary>
        /// A distribution built from no runs at all is not an answer. It would report day zero at every
        /// percentile, which reads as "today" on every screen that draws it.
        /// </summary>
        [Test]
        public void AStartDistributionWithNoRunsBehindIt_IsNotAnAnswer()
        {
            var feature = AForecastableFeature();
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int>(), null, DateTime.UtcNow)]);

            Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature).Source, Is.EqualTo(StartDateSource.Unknown));
        }

        [Test]
        public void AFeatureWithOnlyPerTeamRows_HasNoAnswerOfItsOwn()
        {
            var feature = AForecastableFeature();
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int> { [4] = 10 }, DateTime.UtcNow) { TeamId = 1 }]);

            Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature).Source, Is.EqualTo(StartDateSource.Unknown));
        }

        [Test]
        public void SetStartForecasts_ReplacesWhatWasThereRatherThanAddingToIt()
        {
            var feature = AForecastableFeature();

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int> { [9] = 10 }, null, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.StartRowsOf(feature), Has.Count.EqualTo(1));
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartOf(feature).Forecast!.GetProbability(85), Is.EqualTo(9));
            }
        }

        [Test]
        public void SetStartForecasts_PointsEveryRowBackAtItsFeature()
        {
            var feature = AForecastableFeature();
            feature.Id = 42;

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int> { [1] = 1 }, null, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.StartRowsOf(feature)[0].FeatureId, Is.EqualTo(42));
            }
        }

        /// <summary>
        /// A team with nothing measured takes no part in the run, so it has a completion row with no runs
        /// behind it - and every percentile off an empty histogram is day zero, which every date
        /// projection turns into today. Reported as-is, that team would say it finishes today at every
        /// confidence level: a confident, fabricated answer in exactly the shape a real one arrives in,
        /// for the one case the rest of the product is careful to say nothing about.
        /// </summary>
        [Test]
        public void ATeamWithNothingMeasured_HasNoForecastAtEitherEndRatherThanOneDatedToday()
        {
            var team = new Team { Id = 7, Name = "Never delivered" };
            var feature = new Feature(team, 5);

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast(new SimulationResult(team, feature, 5), DateTime.UtcNow)]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int>(), team, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.CompletionRowsOf(feature).Single().TotalTrials, Is.Zero, "the row is there, it just has nothing behind it");
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).CompletionForecastFor(team), Is.Null);
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartForecastFor(team), Is.Null);
            }
        }

        [Test]
        public void TheForecastsForOneTeam_AreFoundByThatTeam()
        {
            var team = new Team { Id = 7, Name = "Team" };
            var other = new Team { Id = 8, Name = "Other" };

            var feature = new Feature(team, 5);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int> { [3] = 10 }, team, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartForecastFor(team)!.GetProbability(85), Is.EqualTo(3));
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).StartForecastFor(other), Is.Null);
            }
        }

        /// <summary>
        /// A per-team completion row names its team through whichever of the two the store left set: the
        /// navigation is there after a forecast has just run, and only the id survives a round trip.
        /// </summary>
        [Test]
        public void TheCompletionForecastForOneTeam_IsFoundByEitherTheTeamOrItsId()
        {
            var team = new Team { Id = 7, Name = "Team" };
            var feature = new Feature(team, 5);

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([AsJustForecast(team, 4)]);
            Assert.That(ForecastsArrangedForTheFeatures.Of(feature).CompletionForecastFor(team), Is.Not.Null, "found through the team itself");

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([AsReadBackFromTheStore(team.Id, 6)]);
            Assert.That(ForecastsArrangedForTheFeatures.Of(feature).CompletionForecastFor(team), Is.Not.Null, "and through its id alone");
        }

        /// <summary>A row as it comes back from the store, where only the team's id survives.</summary>
        private static WhenForecast AsReadBackFromTheStore(int teamId, int day)
            => new(ASimulationFinishingOn(day), DateTime.UtcNow) { TeamId = teamId };

        /// <summary>A row as it is the moment a forecast has just run, carrying the team itself.</summary>
        private static WhenForecast AsJustForecast(Team team, int day)
            => new(ASimulationFinishingOn(day), DateTime.UtcNow) { TeamId = team.Id };

        private static SimulationResult ASimulationFinishingOn(int day)
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[day] = 10;

            return simulation;
        }

        /// <summary>
        /// A Feature with a completion row for its one team, which is what makes it forecastable, and a
        /// start distribution that lands on day four in every run.
        /// </summary>
        private static Feature AForecastableFeature()
        {
            var team = new Team { Id = 1, Name = "Team" };
            var feature = new Feature(team, 5);

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([AsJustForecast(team, 10)]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(new Dictionary<int, int> { [4] = 10 }, null, DateTime.UtcNow)]);

            return feature;
        }
    }
}
