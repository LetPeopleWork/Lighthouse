using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Promises.Domain;

namespace Lighthouse.Backend.Tests.Modules.Promises.Domain
{
    // The composing builder: contributing (team, feature) pairs ->
    // bucket by team -> Min within a bucket -> carrier -> AggregatedWhenForecast (product across
    // buckets). Deliberately constructible without a Delivery graph, so the grain traps are pinned on a
    // pure target rather than through an EF entity.
    //
    // The three-way fixture below is the kill shot: it produces THREE distinct values from one input,
    // so it separates the correct row grain (0.720) from multiplying feature CDFs (0.684) and from
    // taking the team term off feature.Forecast (0.518). A fixture that cannot separate all three is
    // not coverage - constant-throughput fixtures in particular are point masses whose product IS the
    // number the wrong implementations return.
    public class DeliveryCompletionForecastTest
    {
        private const int TargetDay = 10;
        private const int TailDay = 20;

        // Cumulative probability at TargetDay: Alpha/Checkout .90, Beta/Checkout .80, Beta/Reporting .95.
        private static Dictionary<int, int> AlphaOnCheckout => new() { { TargetDay, 9000 }, { TailDay, 1000 } };

        private static Dictionary<int, int> BetaOnCheckout => new() { { TargetDay, 8000 }, { TailDay, 2000 } };

        private static Dictionary<int, int> BetaOnReporting => new() { { TargetDay, 9500 }, { TailDay, 500 } };

        // A fixed instant: the oldest contributor wins, whatever day it is today.
        private static readonly DateTime OldestCreationTime = new(2026, 7, 20, 8, 0, 0, DateTimeKind.Utc);

        // What was left out is counted per Team, so both rows of a Team carry the same text.
        private const string AlphaExcludedSummary = "3 items excluded for Alpha";
        private const string BetaExcludedSummary = "2 items excluded for Beta";

        [Test]
        public void Build_ThreeWayFixture_IsTheProductOfPerTeamMinimaNotOfFeatureDistributions()
        {
            // Per Team the smallest: Alpha .90, Beta min(.80, .95) = .80; the Delivery is .90 x .80 = .720. Multiplying the two
            // Features gives .684, because Beta counts twice, and taking each Team's part from the Feature's combined forecast gives .518.
            var forecast = BuildThreeWayFixture();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.GetLikelihood(TargetDay), Is.EqualTo(72).Within(0.001));
                Assert.That(HistogramOf(forecast), Is.EqualTo(new Dictionary<int, int> { { TargetDay, 7200 }, { TailDay, 2800 } }));
            }
        }

        [Test]
        public void Build_ThreeWayFixture_IsNeverAboveAnyFeaturesOwnProbabilityAndIsAllowedToEqualOne()
        {
            // The Delivery is never more likely than one of its rows, but it can be equal: here Checkout decides alone and Reporting
            // has room to spare.
            var alpha = TeamNamed(1, "Alpha");
            var beta = TeamNamed(2, "Beta");

            var checkout = FeatureFor([new Row(alpha, 3, AlphaOnCheckout), new Row(beta, 3, BetaOnCheckout)]);
            var reporting = FeatureFor([new Row(beta, 4, BetaOnReporting)]);

            var forecast = OutlookDates.Build([checkout, reporting], ForecastsArrangedForTheFeatures.OfEach([checkout, reporting]))!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.GetLikelihood(TargetDay), Is.LessThanOrEqualTo(ForecastsArrangedForTheFeatures.Of(checkout).Completion().GetLikelihood(TargetDay)));
                Assert.That(forecast.GetLikelihood(TargetDay), Is.LessThanOrEqualTo(ForecastsArrangedForTheFeatures.Of(reporting).Completion().GetLikelihood(TargetDay)));
                Assert.That(forecast.GetLikelihood(TargetDay), Is.EqualTo(ForecastsArrangedForTheFeatures.Of(checkout).Completion().GetLikelihood(TargetDay)).Within(0.001), "equality is legitimate");
            }
        }

        [Test]
        public void Build_OneFeatureSharedByTwoTeams_IsBitIdenticalToThatFeaturesOwnForecast()
        {
            // Two Teams on one Feature. With a single Team the Delivery equals the Feature trivially, which proves nothing.
            var alpha = TeamNamed(1, "Alpha");
            var beta = TeamNamed(2, "Beta");

            var shared = new Feature([(alpha, 3, 6), (beta, 4, 8)]);
            ForecastsArrangedForTheFeatures.Of(shared).ReplaceCompletion([
                new WhenForecast(new Dictionary<int, int> { { 10, 9000 }, { 20, 1000 } })
                {
                    TeamId = alpha.Id,
                    NumberOfItems = 3,
                    CreationTime = new DateTime(2026, 7, 20, 6, 0, 0, DateTimeKind.Utc),
                    FilterApplied = false,
                    ExcludedSummary = null,
                    HasSufficientData = true,
                },
                new WhenForecast(new Dictionary<int, int> { { 12, 8000 }, { 25, 2000 } })
                {
                    TeamId = beta.Id,
                    NumberOfItems = 4,
                    CreationTime = new DateTime(2026, 7, 27, 6, 0, 0, DateTimeKind.Utc),
                    FilterApplied = true,
                    ExcludedSummary = "2 outliers excluded",
                    HasSufficientData = false,
                },
            ]);

            var expected = ForecastsArrangedForTheFeatures.Of(shared).Completion();

            var forecast = OutlookDates.Build([shared], ForecastsArrangedForTheFeatures.OfEach([shared]))!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(HistogramOf(forecast), Is.EqualTo(HistogramOf(expected)), "histogram");
                Assert.That(forecast.TotalTrials, Is.EqualTo(expected.TotalTrials), "total trials");
                Assert.That(forecast.GetLikelihood(TargetDay), Is.EqualTo(expected.GetLikelihood(TargetDay)), "likelihood");
                Assert.That(forecast.GetProbability(70), Is.EqualTo(expected.GetProbability(70)), "70th percentile day");
                Assert.That(forecast.GetProbability(85), Is.EqualTo(expected.GetProbability(85)), "85th percentile day");
                Assert.That(forecast.GetProbability(95), Is.EqualTo(expected.GetProbability(95)), "95th percentile day");
                Assert.That(forecast.NumberOfItems, Is.EqualTo(expected.NumberOfItems), "number of items");
                Assert.That(forecast.CreationTime, Is.EqualTo(expected.CreationTime), "oldest contributor wins");
                Assert.That(forecast.FilterApplied, Is.EqualTo(expected.FilterApplied), "filter applied");
                Assert.That(forecast.ExcludedSummary, Is.EqualTo(expected.ExcludedSummary), "excluded summary");

                // Sufficiency is NOT part of the bit-identity claim. The carriers do not carry it, so the
                // delivery aggregate's flag is false by default rather than by computation, and nothing
                // reads it - Delivery.HasSufficientDataAcrossContributingFeatures owns the rule at the
                // Feature grain. Asserting equality here would pin an accident.
            }
        }

        [Test]
        public void Build_ContributingPairWithNoForecastRow_ReportsNoForecast()
        {
            // A Team added to a Feature after its last forecast has work left and no forecast row. Starting from the forecasts
            // instead of the work would leave that Team out and assume that it is done.
            var alpha = TeamNamed(1, "Alpha");
            var newlySynced = TeamNamed(2, "Beta");

            var checkout = FeatureFor([new Row(alpha, 3, AlphaOnCheckout), new Row(newlySynced, 3, null)]);

            var forecast = OutlookDates.Build([checkout], ForecastsArrangedForTheFeatures.OfEach([checkout]));

            Assert.That(forecast, Is.Null);
        }

        [Test]
        public void Build_PairWhoseWorkIsFinishedAndWhoseRowIsAbsent_IsNotACannotForecast()
        {
            // The simulation writes no row for a Team with nothing left, so a missing row is normal there. Only
            // a Team that still has work and no row stops the date; this one must read as done.
            var alpha = TeamNamed(1, "Alpha");
            var beta = TeamNamed(2, "Beta");

            var checkout = FeatureFor([new Row(alpha, 0, null), new Row(beta, 3, BetaOnCheckout)]);

            Assert.That(OutlookDates.Build([checkout], ForecastsArrangedForTheFeatures.OfEach([checkout])), Is.Not.Null);
        }

        [Test]
        public void Build_TeamWhoseOnlyPairIsFinished_ContributesCertaintyRatherThanCannotForecast()
        {
            // Alpha has nothing left, so it does not take part. The Delivery must read exactly Beta's forecast: not "cannot
            // forecast", and not an empty one that pulls the product to zero.
            var alpha = TeamNamed(1, "Alpha");
            var beta = TeamNamed(2, "Beta");

            var checkout = FeatureFor([new Row(alpha, 0, AlphaOnCheckout), new Row(beta, 3, BetaOnCheckout)]);

            var forecast = OutlookDates.Build([checkout], ForecastsArrangedForTheFeatures.OfEach([checkout]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast, Is.Not.Null);
                Assert.That(forecast!.GetLikelihood(TargetDay), Is.EqualTo(80).Within(0.001));
                Assert.That(HistogramOf(forecast), Is.EqualTo(BetaOnCheckout));
            }
        }

        [Test]
        public void Build_TeamWorkingTwoFeatures_ComposesTheCarrierMetadataAcrossBothOfItsRows()
        {
            // The bit-identity fixture has single-row buckets only, so every carrier there is a straight
            // copy and this composition never runs. DeliveryMetrics reads FilterApplied and
            // ExcludedSummary off the joint forecast and puts both on WhenForecastDto, so an
            // implementation that composes the histogram correctly and drops the metadata regresses the
            // "filter applied" indicator on every delivery whose teams work more than one feature.
            // Within a bucket the rule is the one AggregatedWhenForecast already uses across carriers:
            // FilterApplied is an OR, ExcludedSummary a distinct join, CreationTime the oldest.
            var alpha = TeamNamed(1, "Alpha");
            var beta = TeamNamed(2, "Beta");

            var checkout = new Feature([(alpha, 3, 6), (beta, 3, 6)]) { Id = 1 };
            ForecastsArrangedForTheFeatures.Of(checkout).ReplaceCompletion([
                // Alpha's row must carry a CreationTime too. Left unset it defaults to DateTime.MinValue,
                // which wins the minimum ACROSS carriers and hides whatever the bucket composed - the
                // assertion would then hold for every implementation, including one that composes nothing.
                new WhenForecast(AlphaOnCheckout)
                {
                    TeamId = alpha.Id,
                    HasSufficientData = true,
                    ExcludedSummary = AlphaExcludedSummary,
                    CreationTime = OldestCreationTime.AddDays(1),
                    NumberOfItems = 3,
                },
                new WhenForecast(BetaOnCheckout)
                {
                    TeamId = beta.Id,
                    HasSufficientData = true,
                    FilterApplied = true,
                    ExcludedSummary = BetaExcludedSummary,
                    CreationTime = OldestCreationTime,
                    NumberOfItems = 4,
                },
            ]);

            var reporting = new Feature([(beta, 4, 7)]) { Id = 2 };
            ForecastsArrangedForTheFeatures.Of(reporting).ReplaceCompletion([
                new WhenForecast(BetaOnReporting)
                {
                    TeamId = beta.Id,
                    // One thin row in the bucket. The carrier ANDs, so the delivery inherits it - an
                    // implementation that ORed would report sufficient off this row's sibling.
                    HasSufficientData = false,
                    // The same text as Beta's other row, because it is counted per Team. The Delivery must not repeat it.
                    ExcludedSummary = BetaExcludedSummary,
                    CreationTime = OldestCreationTime.AddDays(2),
                    NumberOfItems = 6,
                },
            ]);

            var forecast = OutlookDates.Build([checkout, reporting], ForecastsArrangedForTheFeatures.OfEach([checkout, reporting]))!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forecast.FilterApplied, Is.True);

                // Exactly once for Beta, even though both of its rows carry it - and Alpha's joined
                // after. Without Distinct() this reads "beta; beta; alpha".
                Assert.That(forecast.ExcludedSummary, Is.EqualTo($"{AlphaExcludedSummary}; {BetaExcludedSummary}"));
                Assert.That(forecast.CreationTime, Is.EqualTo(OldestCreationTime));

                // Summed within the bucket, not maxed: Beta's two rows carry 4 and 6, so its carrier is
                // 10 and the delivery is 13. Taking the larger row instead would read 9.
                Assert.That(forecast.NumberOfItems, Is.EqualTo(13));
                // No check on enough history: that is decided per Feature, not on this combined row.
            }
        }

        [Test]
        public void Build_ContributingPairWhoseRowRanNoTrials_IsUnknownRatherThanACertainty()
        {
            // Min drops a zero-trial contributor, so without this guard the team becomes CDF = 1 - the
            // same silent certainty as a missing row, one shape lower. Feature.TeamsWithoutForecast
            // normally catches it, but only when it can NAME the team: here the pair's Team is not loaded,
            // as on a read path that does not load the Teams.
            var alpha = TeamNamed(1, "Alpha");

            var checkout = new Feature([(alpha, 3, 6)]);
            ForecastsArrangedForTheFeatures.Of(checkout).ReplaceCompletion([
                new WhenForecast(new Dictionary<int, int>()) { TeamId = alpha.Id },
            ]);

            Assert.That(OutlookDates.Build([checkout], ForecastsArrangedForTheFeatures.OfEach([checkout])), Is.Null);
        }

        [Test]
        public void Build_OneTeamsRowsFromDifferentRuns_JoinTheirExcludedSummariesInTheOrderOfTheFeatures()
        {
            // Rows of one Team written by different forecast runs can name different exclusions; the
            // carrier keeps both, in Feature order, whatever order the Delivery hands them in.
            var alpha = TeamNamed(1, "Alpha");

            var checkout = new Feature([(alpha, 3, 6)]) { Id = 1 };
            var reporting = new Feature([(alpha, 4, 7)]) { Id = 2 };
            ForecastsArrangedForTheFeatures.Of(checkout).ReplaceCompletion([
                new WhenForecast(AlphaOnCheckout) { TeamId = alpha.Id, NumberOfItems = 3, ExcludedSummary = AlphaExcludedSummary },
            ]);
            ForecastsArrangedForTheFeatures.Of(reporting).ReplaceCompletion([
                new WhenForecast(BetaOnReporting) { TeamId = alpha.Id, NumberOfItems = 4, ExcludedSummary = BetaExcludedSummary },
            ]);

            var forecast = OutlookDates.Build([reporting, checkout], ForecastsArrangedForTheFeatures.OfEach([reporting, checkout]))!;

            Assert.That(forecast.ExcludedSummary, Is.EqualTo($"{AlphaExcludedSummary}; {BetaExcludedSummary}"));
        }

        [Test]
        public void Build_BucketWhoseRowsExcludeNothing_LeavesTheExcludedSummaryUnset()
        {
            // null, not "". The DTO passes ExcludedSummary straight to WhenForecastDto, where an empty
            // string renders as a filter note about nothing.
            var alpha = TeamNamed(1, "Alpha");

            var checkout = FeatureFor([new Row(alpha, 3, AlphaOnCheckout)]);

            var forecast = OutlookDates.Build([checkout], ForecastsArrangedForTheFeatures.OfEach([checkout]))!;

            Assert.That(forecast.ExcludedSummary, Is.Null);
        }

        private static AggregatedWhenForecast BuildThreeWayFixture()
        {
            var alpha = TeamNamed(1, "Alpha");
            var beta = TeamNamed(2, "Beta");

            var checkout = FeatureFor([new Row(alpha, 3, AlphaOnCheckout), new Row(beta, 3, BetaOnCheckout)]);
            var reporting = FeatureFor([new Row(beta, 4, BetaOnReporting)]);

            return OutlookDates.Build([checkout, reporting], ForecastsArrangedForTheFeatures.OfEach([checkout, reporting]))!;
        }

        private static Dictionary<int, int> HistogramOf(WhenForecast forecast)
        {
            return forecast.SimulationResult.ToDictionary(bucket => bucket.Key, bucket => bucket.Value);
        }

        private static Team TeamNamed(int id, string name)
        {
            return new Team { Id = id, Name = name };
        }

        private static Feature FeatureFor(List<Row> rows)
        {
            var feature = new Feature(rows.Select(row => (row.Team, row.Remaining, row.Remaining + 3)));

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion(rows
                .Where(row => row.Histogram is not null)
                .Select(row => new WhenForecast(row.Histogram!)
                {
                    TeamId = row.Team.Id,
                    NumberOfItems = row.Remaining,
                    HasSufficientData = true,
                }));

            return feature;
        }

        private sealed record Row(Team Team, int Remaining, Dictionary<int, int>? Histogram);
    }
}
