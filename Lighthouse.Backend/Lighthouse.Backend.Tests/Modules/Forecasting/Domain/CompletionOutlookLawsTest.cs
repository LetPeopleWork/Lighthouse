using System.Collections.Immutable;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    /// <summary>
    /// The laws of the completion outlook. Blending is checked on every combination of three outlooks drawn from all
    /// three states over up to three rows and three reasons. What a Delivery's Features add up to is checked on
    /// Deliveries generated from a fixed seed, so a failure names its seed and its case and replays as it is; the cases are
    /// built from a few Features each, so a failing one is already small. The Delivery read is built from the same
    /// Features and forecasts the reader loads from storage.
    /// </summary>
    [TestFixture]
    public class CompletionOutlookLawsTest
    {
        private const int GeneratedDeliveries = 300;

        private const int Seed = 6852;

        private static readonly DateOnly Today = new(2026, 10, 2);

        private static readonly DateTime TwentyDaysOn = new(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc);

        private static readonly int[] AskedPercentiles = [50, 70, 85, 95];

        private static readonly ForecastRow[] Rows =
        [
            new(1, 1, new Dictionary<int, int> { [10] = 1 }),
            new(2, 1, new Dictionary<int, int> { [20] = 1 }),
            new(1, 2, new Dictionary<int, int> { [15] = 1 }),
        ];

        private static readonly NoForecastReason[] Reasons =
        [
            new NoForecastReason.TeamHasNoForecast(2),
            new NoForecastReason.ItemHasNoWorkItems(3),
            new NoForecastReason.ItemHasNoChildren(4),
        ];

        private static readonly IReadOnlyList<CompletionOutlook> EveryOutlook =
        [
            CompletionOutlook.NothingLeft,
            .. NonEmptySubsetsOf(Rows).Select(CompletionOutlook.Forecast),
            .. NonEmptySubsetsOf(Reasons).Select(CompletionOutlook.NoForecast),
        ];

        private static readonly Dictionary<int, int>[] Histograms =
        [
            new() { [5] = 100 },
            new() { [10] = 30, [20] = 40, [30] = 30 },
            new() { [15] = 50, [25] = 50 },
            new() { [5] = 20, [30] = 80 },
        ];

        /// <summary>L1: blending is commutative.</summary>
        [Test]
        public void The_order_in_which_two_outlooks_are_blended_does_not_matter()
        {
            foreach (var (a, b) in EveryPair())
            {
                Assert.That(a.Blend(b), Is.EqualTo(b.Blend(a)), $"Blending {Described(a)} with {Described(b)} must give what blending them the other way round gives.");
            }
        }

        /// <summary>L1: blending is associative.</summary>
        [Test]
        public void The_grouping_in_which_three_outlooks_are_blended_does_not_matter()
        {
            foreach (var (a, b, c) in EveryTriple())
            {
                Assert.That(
                    a.Blend(b).Blend(c),
                    Is.EqualTo(a.Blend(b.Blend(c))),
                    $"Blending {Described(a)}, {Described(b)} and {Described(c)} must not depend on which two are blended first.");
            }
        }

        /// <summary>L1: blending is idempotent.</summary>
        [Test]
        public void Blending_an_outlook_with_itself_changes_nothing()
        {
            foreach (var outlook in EveryOutlook)
            {
                Assert.That(outlook.Blend(outlook), Is.EqualTo(outlook), $"Blending {Described(outlook)} with itself must leave it as it was.");
            }
        }

        /// <summary>L1: nothing left is the identity of blending.</summary>
        [Test]
        public void Blending_with_nothing_left_changes_nothing()
        {
            foreach (var outlook in EveryOutlook)
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(CompletionOutlook.NothingLeft.Blend(outlook), Is.EqualTo(outlook), $"Nothing left blended with {Described(outlook)} must give {Described(outlook)}.");
                    Assert.That(outlook.Blend(CompletionOutlook.NothingLeft), Is.EqualTo(outlook), $"{Described(outlook)} blended with nothing left must give {Described(outlook)}.");
                }
            }
        }

        /// <summary>ReasonsAreNeverLost and AnyReasonWins: a blend keeps every reason of both parts and has no forecast when either part has none.</summary>
        [Test]
        public void A_blend_keeps_every_reason_and_has_no_forecast_when_either_part_has_none()
        {
            foreach (var (a, b) in EveryPair())
            {
                var blended = a.Blend(b);
                var expectedReasons = ReasonsOf(a).Union(ReasonsOf(b)).ToHashSet();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(ReasonsOf(blended), Is.EquivalentTo(expectedReasons), $"Blending {Described(a)} with {Described(b)} must keep every reason of both and add none; it gave {Described(blended)}.");
                    Assert.That(
                        blended is CompletionOutlook.NoForecastOutlook,
                        Is.EqualTo(expectedReasons.Count > 0),
                        $"Blending {Described(a)} with {Described(b)} must have no forecast exactly when one of them has none; it gave {Described(blended)}.");
                }
            }
        }

        /// <summary>The rows of each Team stay apart until display: what is shown hands each Team all of its rows of both parts, once.</summary>
        [Test]
        public void A_blend_hands_each_Team_all_of_its_rows_only_when_it_is_shown()
        {
            foreach (var (a, b) in EveryPair().Where(pair => pair.A is CompletionOutlook.ForecastOutlook && pair.B is CompletionOutlook.ForecastOutlook))
            {
                var shown = ((CompletionOutlook.ForecastOutlook)a.Blend(b)).Combine<IReadOnlyList<IReadOnlyList<ForecastRow>>>(
                    rowsOfOneTeam => [rowsOfOneTeam],
                    teams => [.. teams.SelectMany(team => team)]);

                var expected = RowsOf(a).Union(RowsOf(b)).GroupBy(row => row.TeamId).Select(team => team.ToHashSet()).ToList();

                Assert.That(
                    shown.Select(rowsOfOneTeam => rowsOfOneTeam.ToHashSet()),
                    Is.EquivalentTo(expected).Using<HashSet<ForecastRow>>((x, y) => x.SetEquals(y)),
                    $"Showing {Described(a)} blended with {Described(b)} must hand each Team all of its rows of both, once per Team.");
            }
        }

        /// <summary>
        /// OpenWithoutWorkItemsStops, NeverNothingLeftWhileWorkRemains and ReasonsAreNeverLost, on Deliveries: an open Feature
        /// without Work Items or a Team without a forecast stops the date and is named, a finished Feature without Work Items
        /// adds nothing, and a Delivery is never done today while a Work Item beneath it remains.
        /// </summary>
        [Test]
        public void A_Delivery_is_stopped_named_forecast_or_done_as_its_Features_say()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedDeliveries; index++)
            {
                var features = AGeneratedDelivery(random, index);

                var read = TheDeliveryRead(features);

                ThenTheDeliveryReadsAsItsFeaturesSay(read, features, index);
            }
        }

        /// <summary>More items never give an earlier date: a Delivery that takes on one more Feature is never shown done sooner.</summary>
        [Test]
        public void A_Delivery_that_takes_on_one_more_Feature_is_never_done_sooner()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedDeliveries; index++)
            {
                var before = AGeneratedDeliveryThatCanBeForecast(random, index);
                var oneMore = AGeneratedFeature(random, index * 10 + 9);

                var readBefore = TheDeliveryRead(before);
                var readAfter = TheDeliveryRead([.. before, oneMore]);

                ThenTheDeliveryIsNotDoneSooner(readBefore, readAfter, before, oneMore, index);
            }
        }

        private static void ThenTheDeliveryReadsAsItsFeaturesSay(DeliveryRead read, IReadOnlyList<GeneratedFeature> features, int index)
        {
            var expectedReasons = ExpectedReasonsOf(features);
            var workRemains = features.Any(feature => feature.Work.Any(work => work.Remaining > 0));
            var today = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var context = $"Delivery {index} of seed {Seed}: {string.Join("; ", features)}.";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Reasons, Is.EquivalentTo(expectedReasons), $"The Delivery must name exactly why it has no date. {context}");

                if (expectedReasons.Count > 0)
                {
                    Assert.That(read.Metrics.LikelihoodPercentage, Is.Null, $"A Delivery with a part that cannot be forecast must have no likelihood. {context}");
                    Assert.That(read.Metrics.WhenDistribution, Is.Empty, $"A Delivery with a part that cannot be forecast must show no date. {context}");
                }
                else if (workRemains)
                {
                    Assert.That(read.Metrics.LikelihoodPercentage, Is.Not.Null, $"A Delivery whose remaining work is all forecast must have a likelihood. {context}");
                    Assert.That(
                        read.Metrics.WhenDistribution.Select(percentile => percentile.ExpectedDate),
                        Has.All.GreaterThan(today),
                        $"A Delivery must never be done today while a Work Item beneath it remains. {context}");
                }
                else
                {
                    Assert.That(read.Metrics.LikelihoodPercentage, Is.EqualTo(100), $"A Delivery with nothing left must be certain. {context}");
                    Assert.That(
                        read.Metrics.WhenDistribution.Select(percentile => percentile.ExpectedDate),
                        Has.All.EqualTo(today),
                        $"A Delivery with nothing left must be done today. {context}");
                }
            }
        }

        private static void ThenTheDeliveryIsNotDoneSooner(DeliveryRead before, DeliveryRead after, IReadOnlyList<GeneratedFeature> features, GeneratedFeature oneMore, int index)
        {
            var context = $"Delivery {index} of seed {Seed}: {string.Join("; ", features)}, then {oneMore}.";

            Assert.That(before.Metrics.WhenDistribution, Has.Count.EqualTo(AskedPercentiles.Length), $"The Delivery before must have a date, so its date can be compared. {context}");

            if (after.Metrics.WhenDistribution.Count == 0)
            {
                return;
            }

            var datesBefore = before.Metrics.WhenDistribution.ToDictionary(percentile => percentile.Percentile, percentile => percentile.ExpectedDate);

            foreach (var percentile in after.Metrics.WhenDistribution)
            {
                Assert.That(
                    percentile.ExpectedDate,
                    Is.GreaterThanOrEqualTo(datesBefore[percentile.Percentile]),
                    $"Taking on one more Feature must never make the Delivery done sooner at {percentile.Percentile} %. {context}");
            }
        }

        private static HashSet<NoForecastReason> ExpectedReasonsOf(IReadOnlyList<GeneratedFeature> features)
        {
            var itemsWithoutWorkItems = features
                .Where(feature => feature.Kind == FeatureKind.OpenWithoutWorkItems)
                .Select(feature => (NoForecastReason)new NoForecastReason.ItemHasNoWorkItems(feature.Id));
            var teamsWithoutForecast = features
                .SelectMany(feature => feature.Work)
                .Where(work => work.Remaining > 0 && work.Histogram is null)
                .Select(work => (NoForecastReason)new NoForecastReason.TeamHasNoForecast(work.TeamId));

            return [.. itemsWithoutWorkItems, .. teamsWithoutForecast];
        }

        private static List<GeneratedFeature> AGeneratedDelivery(Random random, int index)
            => [.. Enumerable.Range(0, random.Next(1, 4)).Select(position => AGeneratedFeature(random, index * 10 + position + 1))];

        private static List<GeneratedFeature> AGeneratedDeliveryThatCanBeForecast(Random random, int index)
            => [.. Enumerable.Range(0, random.Next(1, 4)).Select(position => AFeatureWithForecastWork(random, index * 10 + position + 1))];

        private static GeneratedFeature AGeneratedFeature(Random random, int id)
            => (FeatureKind)random.Next(3) switch
            {
                FeatureKind.FinishedWithoutWorkItems => new GeneratedFeature(id, FeatureKind.FinishedWithoutWorkItems, []),
                FeatureKind.OpenWithoutWorkItems => new GeneratedFeature(id, FeatureKind.OpenWithoutWorkItems, []),
                _ => new GeneratedFeature(id, FeatureKind.WithWorkItems, AWorkOfSomeTeams(random, alwaysForecast: false)),
            };

        private static GeneratedFeature AFeatureWithForecastWork(Random random, int id)
            => new(id, FeatureKind.WithWorkItems, AWorkOfSomeTeams(random, alwaysForecast: true, atLeastOneRemains: true));

        private static List<GeneratedWork> AWorkOfSomeTeams(Random random, bool alwaysForecast, bool atLeastOneRemains = false)
        {
            var teams = Enumerable.Range(1, 3).Where(_ => random.Next(2) == 0).ToList();

            if (teams.Count == 0)
            {
                teams.Add(random.Next(1, 4));
            }

            var work = teams
                .Select(teamId => new GeneratedWork(
                    teamId,
                    random.Next(0, 4),
                    alwaysForecast || random.Next(3) > 0 ? Histograms[random.Next(Histograms.Length)] : null))
                .ToList();

            if (atLeastOneRemains && work.All(part => part.Remaining == 0))
            {
                work[0] = work[0] with { Remaining = 1 + random.Next(3) };
            }

            return work;
        }

        private static DeliveryRead TheDeliveryRead(IReadOnlyList<GeneratedFeature> generated)
        {
            var teams = Enumerable.Range(1, 3).ToDictionary(teamId => teamId, teamId => new Team { Id = teamId, Name = $"Team {teamId}" });
            var features = generated.Select(feature => AFeature(feature, teams)).ToList();
            var forecasts = generated.ToDictionary(feature => feature.Id, ForecastOf);

            var delivery = new Delivery("Q4 release", TwentyDaysOn, 1);
            delivery.ReplaceFeatures(features.Select(feature => feature.Id));
            var contents = new DeliveryContents(delivery, features, forecasts);

            return new DeliveryRead(contents.Metrics(Today, [], AskedPercentiles), contents.ReasonsWithoutForecast());
        }

        private static Feature AFeature(GeneratedFeature generated, Dictionary<int, Team> teams)
        {
            var finished = generated.Kind == FeatureKind.FinishedWithoutWorkItems;
            var feature = new Feature(new WorkItemBase
            {
                ReferenceId = $"F-{generated.Id}",
                Name = $"Feature {generated.Id}",
                Type = "Epic",
                State = finished ? "Done" : "In Progress",
                StateCategory = finished ? StateCategories.Done : StateCategories.Doing,
            }, [])
            {
                Id = generated.Id,
            };

            foreach (var work in generated.Work)
            {
                feature.AddOrUpdateWorkForTeam(teams[work.TeamId], work.Remaining, work.Remaining + 2);
            }

            return feature;
        }

        private static ItemForecast ForecastOf(GeneratedFeature feature)
            => new(
                feature.Id,
                [.. feature.Work
                    .Where(work => work.Histogram is not null)
                    .Select(work => new WhenForecast(work.Histogram!)
                    {
                        FeatureId = feature.Id,
                        TeamId = work.TeamId,
                        NumberOfItems = work.Remaining,
                        HasSufficientData = true,
                    })],
                []);

        private static IEnumerable<(CompletionOutlook A, CompletionOutlook B)> EveryPair()
            => EveryOutlook.SelectMany(a => EveryOutlook.Select(b => (a, b)));

        private static IEnumerable<(CompletionOutlook A, CompletionOutlook B, CompletionOutlook C)> EveryTriple()
            => EveryPair().SelectMany(pair => EveryOutlook.Select(c => (pair.A, pair.B, c)));

        private static IEnumerable<T[]> NonEmptySubsetsOf<T>(T[] items)
            => Enumerable.Range(1, (1 << items.Length) - 1).Select(mask => items.Where((_, position) => (mask & (1 << position)) != 0).ToArray());

        private static ImmutableHashSet<NoForecastReason> ReasonsOf(CompletionOutlook outlook)
            => outlook is CompletionOutlook.NoForecastOutlook noForecast ? noForecast.Reasons : [];

        private static ImmutableHashSet<ForecastRow> RowsOf(CompletionOutlook outlook)
            => outlook is CompletionOutlook.ForecastOutlook forecast ? forecast.Rows : [];

        private static string Described(CompletionOutlook outlook) => outlook switch
        {
            CompletionOutlook.ForecastOutlook forecast => $"a forecast of rows [{string.Join(", ", forecast.Rows.Select(row => $"item {row.ItemId} Team {row.TeamId}"))}]",
            CompletionOutlook.NoForecastOutlook noForecast => $"no forecast because [{string.Join(", ", noForecast.Reasons)}]",
            _ => "nothing left",
        };

        private enum FeatureKind
        {
            FinishedWithoutWorkItems,
            OpenWithoutWorkItems,
            WithWorkItems,
        }

        private sealed record GeneratedWork(int TeamId, int Remaining, Dictionary<int, int>? Histogram)
        {
            public override string ToString()
                => $"Team {TeamId} with {Remaining} left, " + (Histogram is null ? "no forecast" : $"done on [{string.Join(", ", Histogram.Select(day => $"day {day.Key} in {day.Value}"))}]");
        }

        private sealed record GeneratedFeature(int Id, FeatureKind Kind, IReadOnlyList<GeneratedWork> Work)
        {
            public override string ToString() => $"Feature {Id} {Kind} ({string.Join(", ", Work)})";
        }

        private sealed record DeliveryRead(DeliveryMetricsProjection Metrics, IReadOnlyList<NoForecastReason> Reasons);
    }
}
