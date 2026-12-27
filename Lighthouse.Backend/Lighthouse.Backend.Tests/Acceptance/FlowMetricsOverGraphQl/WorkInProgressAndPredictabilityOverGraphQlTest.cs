using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// A client asks a unit on any level for its current and past work in progress, its predictability and the forecasts
    /// of the items in progress, and learns exactly what the REST addresses of that unit answer. The past day asked about
    /// is Friday 25 Sep 2026: the item "Refund a payment" was in progress then and is done today.
    /// </summary>
    public class WorkInProgressAndPredictabilityOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private const int LeafUnitTheReaderMayRead = 912;

        private const int LeafUnitTheReaderMayNotRead = 913;

        private const int ItemThatMovedOn = 30123;

        private const int ItemStillOpen = 30124;

        private const int WorkItemStillOpen = 10074;

        private static readonly DateOnly PastDay = new(2026, 9, 25);

        private const string RangeAnswers =
            """
            workInProgress {
              total days { itemIds } blackoutDays
              items {
                id referenceId name type state stateCategory url parentReferenceId isFeature isBlocked
                startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge
                estimate { value displayValue unit } size owningUnitName
              }
            }
            wipComparison { ...snapshot }
            totalWorkItemAgeComparison { ...snapshot }
            predictability { ...score }
            predictabilityFiltered: predictability(view: FILTERED) { ...score }
            predictabilityComparison { score comparison { ...change } }
            """;

        private const string DayAnswers =
            """
            totalWorkItemAge
            itemsInProgress {
              id referenceId name type state stateCategory url parentReferenceId isFeature isBlocked blockedSince
              startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge
              estimate { value displayValue unit } size owningUnitName
              staleness { isStale reasons { kind days stateName } }
              forecasts {
                dates { percentile expectedDate beyondHorizon horizonYears filterApplied excludedSummary }
                unitsWithoutForecast
                outlookReasons { kind count names level }
              }
            }
            """;

        private const string Parts =
            """
            fragment change on MetricComparison { direction metricLabel currentLabel currentValue previousLabel previousValue percentageDelta detailRows { label currentValue previousValue } }
            fragment snapshot on SnapshotComparison { count comparison { ...change } }
            fragment score on PredictabilityScore { score percentiles { percentile value } results { value count } }
            """;

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task Work_in_progress_and_predictability_of_a_range_are_what_REST_answers(int level, int number)
        {
            var unit = await GivenTheUnitAskedAbout(level, number);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, RangeField(RangeAnswers))} }}\n{Parts}");

            var metrics = Answered(answer, "flowMetrics");
            Assert.That(InOneForm(metrics), Is.EqualTo(InOneForm(WhatRestAnswersForTheRange(unit))), "WHAT: GraphQL and REST answer the same unit and range differently. WHY: the page moves from one to the other and nobody may see another number. HOW: answer both from the same rows, comparisons and score.");
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task Items_in_progress_on_a_past_day_are_what_REST_answers(int level, int number)
        {
            var unit = await GivenTheUnitAskedAbout(level, number);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, DayField(PastDay))} }}");

            var day = Answered(answer, "flowMetricsOn");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(InOneForm(WithDatesAsMoments(day)), Is.EqualTo(InOneForm(WithDatesAsMoments(await WhatRestAnswersForTheDay(unit)))), "WHAT: GraphQL and REST answer the items in progress on the same day differently. WHY: age, staleness, blocked since, state and forecasts must not change with the move. HOW: answer both from the same rows, counted to the day asked about.");
                Assert.That(day["itemsInProgress"]!.AsArray(), Has.Count.EqualTo(2), "WHAT: not the two items that were in progress that day. WHY: an empty list would agree with anything. HOW: list what was in progress on the day.");
            }
        }

        [Test]
        public async Task An_item_that_has_moved_on_shows_the_state_it_had_on_the_day_on_an_upper_unit()
        {
            var unit = await GivenTheUnitAskedAbout(3, UpperUnitNumber);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, $"flowMetricsOn(day: \"{PastDay:yyyy-MM-dd}\") {{ itemsInProgress {{ id state staleness {{ reasons {{ kind days stateName }} }} }} }}")} }}");

            var item = ItemIn(Answered(answer, "flowMetricsOn"), ItemThatMovedOn);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(item["state"]!.GetValue<string>(), Is.EqualTo("In Progress"), "WHAT: an item finished since then shows today's state. WHY: the chart of a past day shows that day. HOW: take the state the item held on the day.");
                Assert.That(item["staleness"]!["reasons"]![0]!["days"]!.GetValue<int>(), Is.EqualTo(3), "WHAT: the days in the state are not counted to the day asked about (23 to 25 Sep, counting both). WHY: counting to today makes every past item look older. HOW: judge staleness on the day asked about.");
            }
        }

        [Test]
        public async Task A_Work_Item_numbered_like_a_Feature_has_no_forecasts()
        {
            var unit = await GivenTheUnitAskedAbout(1, LeafUnitNumber);
            await Seed(context =>
            {
                var sameNumber = new Feature { Id = WorkItemStillOpen, ReferenceId = "OTHER-1", Name = "Another thing with the same number", Order = "1" };
                sameNumber.AddOrUpdateWorkForTeam(context.Teams.Single(stored => stored.Id == LeafUnitNumber), 2, 4);
                context.Features.Add(sameNumber);
            });

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, $"flowMetricsOn(day: \"{PastDay:yyyy-MM-dd}\") {{ itemsInProgress {{ id isFeature forecasts {{ unitsWithoutForecast }} }} }}")} }}");

            var item = ItemIn(Answered(answer, "flowMetricsOn"), WorkItemStillOpen);
            Assert.That(item["forecasts"], Is.Null, "WHAT: a Work Item was given the forecasts of the Feature that has its number. WHY: the two are numbered separately. HOW: forecast only rows that are Features.");
        }

        [Test]
        public async Task A_unit_the_reader_may_not_know_is_counted_in_a_forecast_and_never_named()
        {
            var unit = await GivenTheUnitAskedAbout(3, UpperUnitNumber);
            await GivenInesMayRead(unit);
            await GivenInesMayRead(new UnitId(LevelId.FromNumber(1), LeafUnitTheReaderMayRead));

            var answer = await WhenAsked(Ines, $"{{ {UnitField(unit, DayField(PastDay))} }}");

            var forecasts = ItemIn(Answered(answer, "flowMetricsOn"), ItemThatMovedOn)["forecasts"]!;
            var reason = forecasts["outlookReasons"]![0]!;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Does.Contain(NameOfLeafUnit(LeafUnitTheReaderMayRead)), "WHAT: the name the reader may see is not found in the answer's text. WHY: the search for the hidden name would prove nothing. HOW: name the readable unit as it is stored.");
                Assert.That(answer, Does.Not.Contain(NameOfLeafUnit(LeafUnitTheReaderMayNotRead)), "WHAT: the answer names a unit the reader may not read. WHY: its existence is not the reader's to know. HOW: count it and leave its name out.");
                Assert.That(reason["kind"]!.GetValue<string>(), Is.EqualTo("UNIT_HAS_NO_FORECAST"));
                Assert.That(reason["count"]!.GetValue<int>(), Is.EqualTo(2), "WHAT: the unit that is not named is not counted. WHY: the reader would think one unit holds the item back. HOW: count every unit without a forecast.");
                Assert.That(reason["names"]!.AsArray().Select(name => name!.GetValue<string>()), Is.EqualTo(new[] { NameOfLeafUnit(LeafUnitTheReaderMayRead) }));
                Assert.That(forecasts["unitsWithoutForecast"]!.AsArray().Select(name => name!.GetValue<string>()), Is.EqualTo(new[] { NameOfLeafUnit(LeafUnitTheReaderMayRead) }));
                Assert.That(forecasts["dates"]!.AsArray(), Is.Empty, "WHAT: dates were given although a unit cannot be forecast. WHY: a partial forecast reads as a whole one. HOW: give no dates then.");
            }
        }

        [Test]
        public async Task The_Features_of_a_whole_list_are_read_at_once_even_when_two_lists_are_asked_in_one_request()
        {
            var reads = new ConcurrentQueue<int[]>();
            var unit = await GivenTheUnitAskedAbout(3, UpperUnitNumber, services => CountTheReadsOfFeatures(services, reads));
            var list = $"flowMetricsOn(day: \"{PastDay:yyyy-MM-dd}\") {{ itemsInProgress {{ id forecasts {{ unitsWithoutForecast }} }} }}";

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, $"first: {list} second: {list}")} }}");

            Assert.That(CodesIn(answer), Is.Empty, $"WHAT: two lists with forecasts in one request broke or were refused: {Start(answer)}. WHY: a page may ask for both. HOW: give each batch its own services.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reads, Has.Count.InRange(1, 2), "WHAT: the Features were not read once per list. WHY: one read per row does not scale. HOW: load the Features of all rows of a list in one call.");
                Assert.That(reads.Select(ids => ids.Order()), Is.All.EqualTo(new[] { ItemThatMovedOn, ItemStillOpen }), "WHAT: a read did not ask for all Features of the list. WHY: one read per row does not scale. HOW: ask for the ids of all rows at once.");
            }
        }

        [Test]
        public async Task Somebody_who_may_only_read_is_answered_the_sample_the_charts_are_tested_with()
        {
            await GivenMetricsAndForecastsCanBeAsked();
            var leafUnit = await GivenTheLeafUnit(LeafUnitNumber);
            var upperUnit = await GivenTheUpperUnit(3, UpperUnitNumber);
            await GivenInesMayRead(leafUnit);
            await GivenInesMayRead(upperUnit);
            await GivenInesMayRead(new UnitId(LevelId.FromNumber(1), LeafUnitTheReaderMayRead));

            var answered = new JsonObject();
            foreach (var (name, unit) in new[] { ("leafUnit", leafUnit), ("upperUnit", upperUnit) })
            {
                var answer = await WhenAsked(Ines, $"{{ {UnitField(unit, $"{RangeField(RangeAnswers)} {DayField(PastDay)}")} }}\n{Parts}");
                answered[name] = new JsonObject
                {
                    ["flowMetrics"] = Answered(answer, "flowMetrics"),
                    ["flowMetricsOn"] = Answered(answer, "flowMetricsOn"),
                };
            }

            Assert.That(InOneForm(AsCompared(answered)), Is.EqualTo(InOneForm(AsCompared(TheCommittedSample()))), "WHAT: the answers differ from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, values and formats of the sample, or change the sample together with the frontend.");
        }

        [Test]
        public async Task Somebody_without_the_right_learns_nothing_about_a_day_of_a_unit()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(moreSchema: schema => schema.AddTypeExtension<AnotherWayToAUnit>());
            await GivenInesMayRead(await GivenAUnit(1, LeafUnitNumber));
            var asked = $"{{ unitByAnotherWay {{ flowMetricsOn(day: \"{PastDay:yyyy-MM-dd}\") {{ totalWorkItemAge }} }} }}";

            var missing = await WhenAsked(Ines, asked);
            var missingForSomebodyWithTheRight = await WhenAsked(Alex, asked);
            await GivenAnUpperUnitWithItems(2, LeafUnitNumber);
            var stored = await WhenAsked(Ines, asked);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(stored), Is.EqualTo("not-allowed"), $"WHAT: Ines asked for a day of a unit she may not read and was answered {Start(stored)}. WHY: its numbers are for its readers only. HOW: check the read right on the field.");
                Assert.That(CodesIn(missingForSomebodyWithTheRight), Is.EqualTo("not-found"), $"WHAT: Alex asked for a day of a unit that is not stored and was answered {Start(missingForSomebodyWithTheRight)}. WHY: zeros would read as a unit with nothing in progress. HOW: answer not-found.");
                Assert.That(missing, Is.EqualTo(stored), "WHAT: the refusal changes with whether the unit exists. WHY: a stranger could find out which units exist. HOW: check the right before the unit is looked for.");
            }
        }

        private async Task<UnitId> GivenTheUnitAskedAbout(int level, int number, Action<IServiceCollection>? more = null)
        {
            await GivenMetricsAndForecastsCanBeAsked(more);
            return level == 1 ? await GivenTheLeafUnit(number) : await GivenTheUpperUnit(level, number);
        }

        private async Task GivenMetricsAndForecastsCanBeAsked(Action<IServiceCollection>? more = null)
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(services =>
            {
                services.AddSingleton<IDrawStreamFactory>(new DrawsFromAPinnedStartingNumber(7));
                services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
                services.AddSingleton<IWhatTheForecastWaitsFor, NothingWaitsForAnything>();
                services.AddSingleton(TimeProvider.System);
                more?.Invoke(services);
            });
            await GivenABlackoutDay();
        }

        private async Task<UnitId> GivenTheLeafUnit(int number)
        {
            var leafUnit = await GivenALeafUnitWithItems(number);
            await Seed(context =>
            {
                MakeItemsStaleAfterADay(context.Teams.Single(stored => stored.Id == number));
                context.WorkItemBlockedTransitions.Add(new WorkItemBlockedTransition { WorkItemId = WorkItemStillOpen, EnteredAt = At(25, 7) });
            });
            return leafUnit;
        }

        private async Task<UnitId> GivenTheUpperUnit(int level, int number)
        {
            var upperUnit = await GivenAnUpperUnitWithItems(level, number);
            await GivenAUnit(1, LeafUnitTheReaderMayNotRead);
            await Seed(context =>
            {
                var stored = context.Portfolios.Single(entry => entry.Id == number);
                MakeItemsStaleAfterADay(stored);
                var readable = context.Teams.Single(entry => entry.Id == LeafUnitTheReaderMayRead);
                var hidden = context.Teams.Single(entry => entry.Id == LeafUnitTheReaderMayNotRead);
                foreach (var feature in context.Features.Where(entry => entry.Id == ItemThatMovedOn || entry.Id == ItemStillOpen).ToList())
                {
                    feature.AddOrUpdateWorkForTeam(readable, 3, 5);
                    if (feature.Id == ItemThatMovedOn)
                    {
                        feature.AddOrUpdateWorkForTeam(hidden, 2, 4);
                    }
                }

                context.Set<WhenForecast>().Add(new WhenForecast(new Dictionary<int, int> { [10] = 100 })
                {
                    FeatureId = ItemStillOpen,
                    TeamId = LeafUnitTheReaderMayRead,
                    NumberOfItems = 3,
                    HasSufficientData = true,
                    CreationTime = At(30, 8),
                });
                context.FeatureStateTransitions.Add(new FeatureStateTransition { FeatureId = ItemThatMovedOn, FromState = "To Do", ToState = "In Progress", TransitionedAt = At(23, 8) });
                context.FeatureStateTransitions.Add(new FeatureStateTransition { FeatureId = ItemThatMovedOn, FromState = "In Progress", ToState = "Done", TransitionedAt = At(28, 22) });
                context.FeatureBlockedTransitions.Add(new FeatureBlockedTransition { FeatureId = ItemStillOpen, PortfolioId = number, PortfolioLevelId = upperUnit.Level.ToNumber(), EnteredAt = At(25, 7) });
            });

            return upperUnit;
        }

        private static void MakeItemsStaleAfterADay(Unit unit)
        {
            unit.StalenessThresholdDays = 1;
            unit.BlockedStalenessThresholdDays = 1;
        }

        private static void CountTheReadsOfFeatures(IServiceCollection services, ConcurrentQueue<int[]> reads)
        {
            const string AsTheModuleRegistersIt = "as the module registers it";
            var module = new ServiceCollection();
            module.AddWorkItems();
            var registered = module.Single(service => service.ServiceType == typeof(IFeatureWorkReader));
            services.AddKeyedScoped(typeof(IFeatureWorkReader), AsTheModuleRegistersIt, registered.ImplementationType!);
            services.AddScoped<IFeatureWorkReader>(provider =>
            {
                var reader = provider.GetRequiredKeyedService<IFeatureWorkReader>(AsTheModuleRegistersIt);
                var counting = new Mock<IFeatureWorkReader>();
                counting.Setup(port => port.FeaturesWithTheirWork(It.IsAny<IReadOnlyCollection<int>>()))
                    .Returns((IReadOnlyCollection<int> ids) =>
                    {
                        reads.Enqueue([.. ids]);
                        return reader.FeaturesWithTheirWork(ids);
                    });
                return counting.Object;
            });
        }

        private static string UnitField(UnitId unit, string asked) => $"unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ {asked} }}";

        private static string RangeField(string asked) => $"flowMetrics(from: \"{FirstDay:yyyy-MM-dd}\", to: \"{LastDay:yyyy-MM-dd}\") {{ {asked} }}";

        private static string DayField(DateOnly day) => $"flowMetricsOn(day: \"{day:yyyy-MM-dd}\") {{ {DayAnswers} }}";

        private static string NameOfLeafUnit(int number) => $"Checkout 1-{number}";

        private static string Start(string answer) => answer.Length > 400 ? $"{answer[..400]}..." : answer;

        private static DateTime At(int dayOfSeptember, int hour) => new(2026, 9, dayOfSeptember, hour, 0, 0, DateTimeKind.Utc);

        private static JsonNode Answered(string answer, string field)
        {
            var found = JsonNode.Parse(answer)?["data"]?["unit"]?[field];
            Assert.That(found, Is.Not.Null, $"WHAT: {field} of a unit the caller may read was answered {Start(answer)}. WHY: its readers see current and past work in progress, predictability and forecasts. HOW: answer {field} of the unit with every field asked for.");
            return found!.DeepClone();
        }

        private static JsonNode ItemIn(JsonNode day, int id)
            => day["itemsInProgress"]!.AsArray().Single(item => item!["id"]!.GetValue<int>() == id)!;

        /// <summary>The sample's two units, each date of a forecast as the moment it names.</summary>
        private static JsonNode AsCompared(JsonNode units)
        {
            var copy = units.DeepClone();
            foreach (var (_, unit) in copy.AsObject())
            {
                unit!["flowMetricsOn"] = WithDatesAsMoments(unit["flowMetricsOn"]!);
            }

            return copy;
        }

        private static JsonNode TheCommittedSample()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return JsonNode.Parse(File.ReadAllText(Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "flow-metrics", "samples", "work-in-progress-answers.json")))!;
        }

        private static JsonNode WithDatesAsMoments(JsonNode answer)
        {
            var copy = answer.DeepClone();
            foreach (var item in copy["itemsInProgress"]!.AsArray())
            {
                foreach (var date in item!["forecasts"]?["dates"]?.AsArray() ?? [])
                {
                    var moment = DateTimeOffset.Parse(date!["expectedDate"]!.GetValue<string>(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
                    date["expectedDate"] = moment.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
                }
            }

            return copy;
        }

        private JsonObject WhatRestAnswersForTheRange(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var (start, end) = (FirstDay.ToDateTime(TimeOnly.MinValue), LastDay.ToDateTime(TimeOnly.MinValue));
            var openToReader = OpenToTheReader.EveryUnitOf(scope.ServiceProvider);
            if (unit.Level.IsUpper)
            {
                var upper = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, openToReader);
                var score = Shown(upper.GetMultiItemForecastPredictabilityScore(unit.Number, start, end));
                return Range(
                    PerDay(Shown(upper.GetFeaturesInProgressOverTime(unit.Number, start, end))),
                    Shown(upper.GetWipOverviewInfo(unit.Number, start, end)),
                    Shown(upper.GetTotalWorkItemAgeInfo(unit.Number, start, end)),
                    score,
                    score,
                    Shown(upper.GetPredictabilityScoreInfo(unit.Number, start, end)));
            }

            var leaf = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, openToReader);
            return Range(
                PerDay(Shown(leaf.GetWorkInProgressOverTime(unit.Number, start, end))),
                Shown(leaf.GetWipOverviewInfo(unit.Number, start, end)),
                Shown(leaf.GetTotalWorkItemAgeInfo(unit.Number, start, end)),
                Shown(leaf.GetMultiItemForecastPredictabilityScore(unit.Number, start, end)),
                Shown(leaf.GetMultiItemForecastPredictabilityScore(unit.Number, start, end, "filtered")),
                Shown(leaf.GetPredictabilityScoreInfo(unit.Number, start, end)));
        }

        private async Task<JsonObject> WhatRestAnswersForTheDay(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var day = PastDay.ToDateTime(TimeOnly.MinValue);
            var openToReader = OpenToTheReader.EveryUnitOf(scope.ServiceProvider);
            if (unit.Level.IsUpper)
            {
                var upper = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, openToReader);
                upper.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
                var features = Shown(await upper.GetInProgressFeatures(unit.Number, day)).ToList();
                return Day(Shown(upper.GetTotalWorkItemAge(unit.Number, day)), features.Select(Row));
            }

            var leaf = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, openToReader);
            return Day(Shown(leaf.GetTotalWorkItemAge(unit.Number, day)), Shown(leaf.GetCurrentWipForTeam(unit.Number, day)).Select(Row).ToList());
        }

        private static JsonObject Day(int totalWorkItemAge, IEnumerable<JsonObject> rows)
            => new() { ["totalWorkItemAge"] = totalWorkItemAge, ["itemsInProgress"] = new JsonArray([.. rows]) };

        private static JsonObject Row(WorkItemDto item)
        {
            var feature = item as FeatureDto;
            var row = ListFields(item, feature is not null, feature?.Size, feature?.OwningTeam);
            row["blockedSince"] = Instant(item.BlockedSince);
            row["staleness"] = new JsonObject
            {
                ["isStale"] = item.IsStale,
                ["reasons"] = new JsonArray([.. (item.StaleReasons ?? []).Select(reason => new JsonObject { ["kind"] = Word(reason.Kind.ToString()), ["days"] = reason.Days, ["stateName"] = reason.StateName })]),
            };
            row["forecasts"] = feature is null ? null : Forecasts(feature);
            return row;
        }

        /// <summary>What a list of items shows of each item.</summary>
        private static JsonObject ListFields(WorkItemDto item, bool isFeature, int? size, string? owningUnitName) => new()
        {
            ["id"] = item.Id,
            ["referenceId"] = item.ReferenceId,
            ["name"] = item.Name,
            ["type"] = item.Type,
            ["state"] = item.State,
            ["stateCategory"] = item.StateCategory.ToString().ToUpperInvariant(),
            ["url"] = item.Url,
            ["parentReferenceId"] = item.ParentWorkItemReference,
            ["isFeature"] = isFeature,
            ["isBlocked"] = item.IsBlocked,
            ["startedDate"] = Instant(item.StartedDate),
            ["closedDate"] = Instant(item.ClosedDate),
            ["currentStateEnteredAt"] = Instant(item.CurrentStateEnteredAt),
            ["startedDay"] = DayText(item.StartedDay),
            ["closedDay"] = DayText(item.ClosedDay),
            ["currentStateEnteredDay"] = DayText(item.CurrentStateEnteredDay),
            ["cycleTime"] = item.CycleTime,
            ["workItemAge"] = item.WorkItemAge,
            ["estimate"] = item.Estimate is { } estimate ? new JsonObject { ["value"] = estimate.Value, ["displayValue"] = estimate.DisplayValue, ["unit"] = estimate.Unit } : null,
            ["size"] = size,
            ["owningUnitName"] = owningUnitName,
        };

        private static JsonObject Forecasts(FeatureDto feature) => new()
        {
            ["dates"] = new JsonArray([.. feature.Forecasts.Select(date => new JsonObject
            {
                ["percentile"] = date.Probability,
                ["expectedDate"] = Instant(date.ExpectedDate),
                ["beyondHorizon"] = date.BeyondHorizon,
                ["horizonYears"] = date.HorizonYears,
                ["filterApplied"] = date.FilterApplied,
                ["excludedSummary"] = date.ExcludedSummary,
            })]),
            ["unitsWithoutForecast"] = new JsonArray([.. feature.TeamsWithoutForecast.Select(name => JsonValue.Create(name))]),
            ["outlookReasons"] = new JsonArray([.. feature.OutlookReasons.Select(reason => new JsonObject
            {
                ["kind"] = reason.Kind == "TeamHasNoForecast" ? "UNIT_HAS_NO_FORECAST" : Word(reason.Kind),
                ["count"] = reason.Count,
                ["names"] = new JsonArray([.. reason.Names.Select(name => JsonValue.Create(name))]),
                ["level"] = reason.Level,
            })]),
        };

        private static JsonObject Range(JsonObject workInProgress, WipOverviewInfoDto wip, TotalWorkItemAgeInfoDto age, ForecastPredictabilityScore score, ForecastPredictabilityScore filtered, PredictabilityScoreInfoDto comparison) => new()
        {
            ["workInProgress"] = workInProgress,
            ["wipComparison"] = new JsonObject { ["count"] = wip.Count, ["comparison"] = Change(wip.Comparison) },
            ["totalWorkItemAgeComparison"] = new JsonObject { ["count"] = age.TotalAge, ["comparison"] = Change(age.Comparison) },
            ["predictability"] = Score(score),
            ["predictabilityFiltered"] = Score(filtered),
            ["predictabilityComparison"] = new JsonObject { ["score"] = comparison.Score, ["comparison"] = Change(comparison.Comparison) },
        };

        private static JsonObject Score(ForecastPredictabilityScore score) => new()
        {
            ["score"] = score.PredictabilityScore,
            ["percentiles"] = new JsonArray([.. score.Percentiles.Select(percentile => new JsonObject { ["percentile"] = percentile.Percentile, ["value"] = percentile.Value })]),
            ["results"] = new JsonArray([.. score.ForecastResults.OrderBy(result => result.Key).Select(result => new JsonObject { ["value"] = result.Key, ["count"] = result.Value })]),
        };

        private static JsonObject PerDay<TItem>(RunChartDataDto<TItem> data)
            where TItem : RunChartWorkItemDto
        {
            var days = data.WorkItemsPerUnitOfTime.OrderBy(day => day.Key).Select(day => day.Value).ToList();
            return new JsonObject
            {
                ["total"] = data.Total,
                ["days"] = new JsonArray([.. days.Select(items => new JsonObject { ["itemIds"] = new JsonArray([.. items.Select(item => JsonValue.Create(item.Id))]) })]),
                ["blackoutDays"] = new JsonArray([.. data.BlackoutDayIndices.Select(day => JsonValue.Create(day))]),
                ["items"] = new JsonArray([.. days.SelectMany(items => items).DistinctBy(item => item.Id).Select(item => ListFields(item, item is PortfolioRunChartWorkItemDto, (item as PortfolioRunChartWorkItemDto)?.Size, (item as PortfolioRunChartWorkItemDto)?.OwningTeam))]),
            };
        }

        private static JsonObject Change(InfoWidgetComparisonDto comparison) => new()
        {
            ["direction"] = comparison.Direction.ToUpperInvariant(),
            ["metricLabel"] = comparison.MetricLabel,
            ["currentLabel"] = comparison.CurrentLabel,
            ["currentValue"] = comparison.CurrentValue,
            ["previousLabel"] = comparison.PreviousLabel,
            ["previousValue"] = comparison.PreviousValue,
            ["percentageDelta"] = comparison.PercentageDelta,
            ["detailRows"] = comparison.DetailRows is { } rows
                ? new JsonArray([.. rows.Select(row => new JsonObject { ["label"] = row.Label, ["currentValue"] = row.CurrentValue, ["previousValue"] = row.PreviousValue })])
                : null,
        };

        /// <summary>A name of the product as the schema writes an enum value.</summary>
        private static string Word(string name)
            => string.Concat(name.Select((letter, place) => place > 0 && char.IsUpper(letter) ? $"_{letter}" : $"{letter}")).ToUpperInvariant();

        private static string? Instant(DateTime? moment)
            => moment is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) : null;

        private static string? DayText(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;
    }
}
