using System.Globalization;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// A client asks a unit on any level how long its finished items took, which of them are outliers, how many kept to the
    /// Service Level Expectation and how old its items are, and learns exactly what the REST addresses of that unit answer.
    /// Items go from In Progress through Review to Done, and the unit measures the way to Review as a Cycle Time of its own.
    /// Six items closed in the range, five in the ten days before, and one waits in Review.
    /// </summary>
    public class CycleTimesAndAgesOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private const int ToReview = 4;

        private const int NotADefinitionOfTheUnit = 99;

        private static readonly DateOnly PastDay = new(2026, 9, 25);

        private const string RangeAnswers =
            """
            cycleTimes { ...times }
            cycleTimesToReview: cycleTimes(definitionId: 4) { ...times }
            withinSle { verdict closedCount withinCount slePercentile sleDays sharePercent minimumClosed comparison { ...change } }
            ageInStatePercentiles { state percentiles { ...days } }
            """;

        private const string DayAnswers = "workItemAgePercentiles { ...days }";

        private const string Times =
            """
            fragment times on CycleTimes {
              items {
                id referenceId name type state stateCategory url parentReferenceId isFeature isBlocked
                startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge
                estimate { value displayValue unit } size owningUnitName
                namedCycleTimes { definitionId days endDate }
                forecasts { dates { percentile } unitsWithoutForecast outlookReasons { kind count names level } }
              }
              percentiles { ...days }
              comparison { percentiles { ...days } comparison { ...change } }
              outliers { limit itemIds }
            }
            fragment days on PercentileValue { percentile value }
            fragment change on MetricComparison { direction metricLabel currentLabel currentValue previousLabel previousValue percentageDelta detailRows { label currentValue previousValue } }
            """;

        [TestCase(1, LeafUnitNumber, "2026-09-21", "2026-09-30")]
        [TestCase(3, UpperUnitNumber, "2026-09-21", "2026-09-30")]
        [TestCase(1, LeafUnitNumber, "2026-09-23", "2026-09-23")]
        [TestCase(3, UpperUnitNumber, "2026-06-01", "2026-06-05")]
        public async Task Cycle_Times_and_ages_are_what_REST_answers(int level, int number, string from, string to)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);
            var (start, end) = (Day(from), Day(to));

            var answer = await WhenAsked(Alex, Question(unit, start, end, end));

            Assert.That(InOneForm(Answered(answer)), Is.EqualTo(InOneForm(await WhatRestSays(unit, start, end))), "WHAT: GraphQL and REST answer the same unit, range and Cycle Time differently. WHY: the page moves from one to the other and nobody may see another item, number, limit or outlier. HOW: answer both from the same items, percentiles, comparison, outlier rule and share, for the range and the Cycle Time asked about, and count ages to the day asked about.");
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task A_Cycle_Time_the_unit_does_not_have_has_no_items_no_percentiles_and_no_limit(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, RangeField(FirstDay, LastDay, $"cycleTimes(definitionId: {NotADefinitionOfTheUnit}) {{ items {{ id }} percentiles {{ value }} comparison {{ percentiles {{ value }} }} outliers {{ limit itemIds }} }}"))} }}");

            var nothing = JsonNode.Parse("""{ "items": [], "percentiles": [], "comparison": { "percentiles": [] }, "outliers": { "limit": null, "itemIds": [] } }""");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty, $"WHAT: a Cycle Time that was removed meanwhile is refused: {Start(answer)}. WHY: the chart would say it could not be loaded, where it is empty today. HOW: answer nothing measured.");
                Assert.That(InOneForm(JsonNode.Parse(answer)?["data"]?["unit"]?["flowMetrics"]?["cycleTimes"]), Is.EqualTo(InOneForm(nothing)), "WHAT: something was measured for a Cycle Time the unit does not have. WHY: the reader would take the numbers of another Cycle Time for the one chosen. HOW: hand the definition asked for to every answer below cycleTimes.");
            }
        }

        [Test]
        public async Task Somebody_who_may_only_read_is_answered_the_sample_the_charts_are_tested_with()
        {
            await GivenMetricsCanBeAsked();
            var leafUnit = await GivenTheUnit(1, LeafUnitNumber);
            var upperUnit = await GivenTheUnit(3, UpperUnitNumber);
            await GivenInesMayRead(leafUnit);
            await GivenInesMayRead(upperUnit);

            var answered = new JsonObject
            {
                ["leafUnit"] = Answered(await WhenAsked(Ines, Question(leafUnit, FirstDay, LastDay, PastDay))),
                ["upperUnit"] = Answered(await WhenAsked(Ines, Question(upperUnit, FirstDay, LastDay, PastDay))),
            };

            Assert.That(InOneForm(answered), Is.EqualTo(InOneForm(TheCommittedSample())), "WHAT: the answers differ from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, values and formats of the sample, or change the sample together with the frontend.");
        }

        private async Task GivenMetricsCanBeAsked()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(services =>
            {
                services.AddSingleton<IDrawStreamFactory>(new DrawsFromAPinnedStartingNumber(7));
                services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
                services.AddSingleton<IWhatTheForecastWaitsFor, NothingWaitsForAnything>();
                services.AddSingleton(TimeProvider.System);
            });
            await GivenABlackoutDay();
        }

        /// <summary>Only the leaf unit has a Service Level Expectation: 85% within 5 days.</summary>
        private Task<UnitId> GivenTheUnit(int level, int number) => level == 1 ? GivenTheLeafUnit(number) : GivenTheUpperUnit(level, number);

        private async Task<UnitId> GivenTheLeafUnit(int number)
        {
            var unit = await GivenALeafUnitWithItems(number);
            await Seed(context =>
            {
                var stored = context.Teams.Single(entry => entry.Id == number);
                GiveItsOwnCycleTimeAndABaseline(stored);
                stored.ServiceLevelExpectationProbability = 85;
                stored.ServiceLevelExpectationRange = 5;

                var waiting = context.WorkItems.Single(item => item.Name == "Pay by invoice");
                (waiting.State, waiting.CurrentStateEnteredAt) = ("Review", At(29, 8));
                context.WorkItems.AddRange(MoreItemsOf(unit, "User Story").Select(item => new WorkItem(item, stored) { Id = item.Id, CurrentStateEnteredAt = item.CurrentStateEnteredAt }));
            });
            await Seed(context => context.WorkItemStateTransitions.AddRange(context.WorkItems.ToList().SelectMany(WayOf).Select(step => new WorkItemStateTransition { WorkItemId = step.Item, FromState = step.From, ToState = step.To, TransitionedAt = step.At })));
            return unit;
        }

        private async Task<UnitId> GivenTheUpperUnit(int level, int number)
        {
            var unit = await GivenAnUpperUnitWithItems(level, number);
            var more = MoreItemsOf(unit, "Epic");
            await Seed(context =>
            {
                var stored = context.Portfolios.Single(entry => entry.Id == number);
                GiveItsOwnCycleTimeAndABaseline(stored);

                var waiting = context.Features.Single(item => item.Name == "Pay by invoice");
                (waiting.State, waiting.CurrentStateEnteredAt) = ("Review", At(29, 8));
                foreach (var item in more)
                {
                    var feature = new Feature(item) { Id = item.Id, CurrentStateEnteredAt = item.CurrentStateEnteredAt };
                    feature.IsHeldBy(stored);
                    context.Features.Add(feature);
                }
            });
            using (var scope = TheHarness.NewScope())
            {
                await StoredItemHolders.GiveEachClaimedItemItsHolder(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), [.. more.Select(item => item.Id)], CancellationToken.None);
            }

            await Seed(context => context.FeatureStateTransitions.AddRange(context.Features.ToList().SelectMany(WayOf).Select(step => new FeatureStateTransition { FeatureId = step.Item, FromState = step.From, ToState = step.To, TransitionedAt = step.At })));
            return unit;
        }

        private static void GiveItsOwnCycleTimeAndABaseline(Unit unit)
        {
            unit.DoingStates = ["In Progress", "Review"];
            unit.CycleTimeDefinitions = [new CycleTimeDefinition { Id = ToReview, Name = "To Review", StartState = "In Progress", EndState = "Review" }];
            unit.ProcessBehaviourChartBaselineStartDate = At(1, 0);
            unit.ProcessBehaviourChartBaselineEndDate = At(20, 0);
        }

        /// <summary>Three more items closed in the range, the last one after seven weeks, and four closed in the ten days before.</summary>
        private static List<WorkItemBase> MoreItemsOf(UnitId unit, string type)
        {
            var place = (unit.Level.ToNumber() * 10000) + (unit.Number * 10);
            return
            [
                AnItem(place + 6, "Show the receipt", type, At(22, 8), At(24, 9)),
                AnItem(place + 7, "Pay in instalments", type, At(22, 9), At(25, 9)),
                AnItem(place + 8, "Pay in another currency", type, new DateTime(2026, 8, 10, 8, 0, 0, DateTimeKind.Utc), At(30, 9)),
                AnItem(place + 9, "Remember the address", type, At(10, 8), At(12, 9)),
                AnItem(place + 10, "Ask for the postcode", type, At(7, 8), At(15, 9)),
                AnItem(place + 11, "Explain a refused card", type, At(14, 8), At(16, 9)),
                AnItem(place + 12, "Show the accepted cards", type, At(17, 8), At(18, 9)),
            ];
        }

        private static WorkItemBase AnItem(int id, string name, string type, DateTime started, DateTime closed) => new()
        {
            Id = id,
            ReferenceId = $"PAY-{id}",
            ParentReferenceId = "PAY-1",
            Name = name,
            Type = type,
            State = "Done",
            StateCategory = StateCategories.Done,
            Url = $"https://tracker.example/PAY-{id}",
            Order = id.ToString(CultureInfo.InvariantCulture),
            CreatedDate = started.AddDays(-2),
            StartedDate = started,
            ClosedDate = closed,
            CurrentStateEnteredAt = closed,
        };

        /// <summary>Every item went into Review a day after it was started and closed from there; the one still open did so on the 29th.</summary>
        private static IEnumerable<(int Item, string From, string To, DateTime At)> WayOf(WorkItemBase item)
        {
            var started = item.StartedDate!.Value;
            yield return (item.Id, "To Do", "In Progress", started);
            yield return (item.Id, "In Progress", "Review", item.ClosedDate is null ? item.CurrentStateEnteredAt!.Value : started.AddDays(1));
            if (item.ClosedDate is { } closed)
            {
                yield return (item.Id, "Review", "Done", closed);
            }
        }

        private static string Question(UnitId unit, DateOnly from, DateOnly to, DateOnly day)
            => $"{{ {UnitField(unit, $"{RangeField(from, to, RangeAnswers)} flowMetricsOn(day: \"{day:yyyy-MM-dd}\") {{ {DayAnswers} }}")} }}\n{Times}";

        private static string UnitField(UnitId unit, string asked) => $"unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ {asked} }}";

        private static string RangeField(DateOnly from, DateOnly to, string asked) => $"flowMetrics(from: \"{from:yyyy-MM-dd}\", to: \"{to:yyyy-MM-dd}\") {{ {asked} }}";

        private static string Start(string answer) => answer.Length > 400 ? $"{answer[..400]}..." : answer;

        private static DateTime At(int dayOfSeptember, int hour) => new(2026, 9, dayOfSeptember, hour, 0, 0, DateTimeKind.Utc);

        private static DateOnly Day(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static JsonNode Answered(string answer)
        {
            var found = JsonNode.Parse(answer)?["data"]?["unit"];
            Assert.That(found, Is.Not.Null, $"WHAT: Cycle Times, the share within the SLE and ages of a unit the caller may read were answered {Start(answer)}. WHY: its readers see how long items take and how old they are. HOW: answer cycleTimes, withinSle and ageInStatePercentiles of the range and workItemAgePercentiles of the day, with every field asked for.");
            return found!.DeepClone();
        }

        private static JsonNode TheCommittedSample()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return JsonNode.Parse(File.ReadAllText(Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "flow-metrics", "samples", "cycle-times-answers.json")))!;
        }

        private async Task<JsonObject> WhatRestSays(UnitId unit, DateOnly from, DateOnly to)
        {
            using var scope = TheHarness.NewScope();
            var (number, start, end) = (unit.Number, from.ToDateTime(TimeOnly.MinValue), to.ToDateTime(TimeOnly.MinValue));
            var openToReader = OpenToTheReader.EveryUnitOf(scope.ServiceProvider);
            if (unit.Level.IsUpper)
            {
                var upper = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, openToReader);
                upper.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
                return Answers(
                    TimesOf(Shown(await upper.GetCycleTimeData(number, start, end)), Shown(upper.GetCycleTimePercentiles(number, start, end)), Shown(upper.GetCycleTimePercentilesInfo(number, start, end)), Shown(upper.GetCycleTimeOutliers(number, start, end))),
                    TimesOf(Shown(await upper.GetCycleTimeData(number, start, end, ToReview)), Shown(upper.GetCycleTimePercentiles(number, start, end, ToReview)), Shown(upper.GetCycleTimePercentilesInfo(number, start, end, ToReview)), Shown(upper.GetCycleTimeOutliers(number, start, end, ToReview))),
                    Shown(upper.GetWithinSleInfo(number, start, end)),
                    Shown(upper.GetAgeInStatePercentiles(number, start, end)),
                    Shown(upper.GetWorkItemAgePercentiles(number, start, end)));
            }

            var leaf = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, openToReader);
            return Answers(
                TimesOf(Shown(leaf.GetCycleTimeDataForTeam(number, start, end)), Shown(leaf.GetCycleTimePercentilesForTeam(number, start, end)), Shown(leaf.GetCycleTimePercentilesInfo(number, start, end)), Shown(leaf.GetCycleTimeOutliers(number, start, end))),
                TimesOf(Shown(leaf.GetCycleTimeDataForTeam(number, start, end, ToReview)), Shown(leaf.GetCycleTimePercentilesForTeam(number, start, end, ToReview)), Shown(leaf.GetCycleTimePercentilesInfo(number, start, end, ToReview)), Shown(leaf.GetCycleTimeOutliers(number, start, end, ToReview))),
                Shown(leaf.GetWithinSleInfo(number, start, end)),
                Shown(leaf.GetAgeInStatePercentilesForTeam(number, start, end)),
                Shown(leaf.GetWorkItemAgePercentilesForTeam(number, start, end)));
        }

        private static JsonObject Answers(JsonObject times, JsonObject timesToReview, WithinSleInfoDto share, IEnumerable<AgeInStatePercentilesDto> states, IEnumerable<PercentileValue> ages) => new()
        {
            ["flowMetrics"] = new JsonObject
            {
                ["cycleTimes"] = times,
                ["cycleTimesToReview"] = timesToReview,
                ["withinSle"] = new JsonObject
                {
                    ["verdict"] = share.Verdict switch { WithinSleVerdict.NoSle => "NO_SLE", WithinSleVerdict.TooFew => "TOO_FEW", _ => "MEASURED" },
                    ["closedCount"] = share.ClosedCount,
                    ["withinCount"] = share.WithinCount,
                    ["slePercentile"] = share.SlePercentile,
                    ["sleDays"] = share.SleDays,
                    ["sharePercent"] = share.SharePercent,
                    ["minimumClosed"] = share.MinimumClosed,
                    ["comparison"] = Change(share.Comparison),
                },
                ["ageInStatePercentiles"] = new JsonArray([.. states.Select(state => new JsonObject { ["state"] = state.State, ["percentiles"] = Percentiles(state.Percentiles.Select(entry => (entry.Percentile, entry.Value))) })]),
            },
            ["flowMetricsOn"] = new JsonObject { ["workItemAgePercentiles"] = Percentiles(ages.Select(entry => (entry.Percentile, entry.Value))) },
        };

        private static JsonObject TimesOf(IEnumerable<WorkItemDto> items, IEnumerable<PercentileValue> percentiles, CycleTimePercentilesInfoDto comparison, CycleTimeOutliersDto outliers) => new()
        {
            ["items"] = new JsonArray([.. items.Select(Row)]),
            ["percentiles"] = Percentiles(percentiles.Select(entry => (entry.Percentile, entry.Value))),
            ["comparison"] = new JsonObject
            {
                ["percentiles"] = Percentiles(comparison.Percentiles.Select(entry => (entry.Percentile, entry.Value))),
                ["comparison"] = Change(comparison.Comparison),
            },
            ["outliers"] = new JsonObject
            {
                ["limit"] = outliers.UpperNaturalProcessLimit,
                ["itemIds"] = new JsonArray([.. outliers.OutlierWorkItemIds.Select(id => JsonValue.Create(id))]),
            },
        };

        private static JsonArray Percentiles(IEnumerable<(int Percentile, int Value)> percentiles)
            => new([.. percentiles.Select(entry => new JsonObject { ["percentile"] = entry.Percentile, ["value"] = entry.Value })]);

        private static JsonObject Row(WorkItemDto item) => new()
        {
            ["id"] = item.Id,
            ["referenceId"] = item.ReferenceId,
            ["name"] = item.Name,
            ["type"] = item.Type,
            ["state"] = item.State,
            ["stateCategory"] = item.StateCategory.ToString().ToUpperInvariant(),
            ["url"] = item.Url,
            ["parentReferenceId"] = item.ParentWorkItemReference,
            ["isFeature"] = item is FeatureDto,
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
            ["size"] = (item as FeatureDto)?.Size,
            ["owningUnitName"] = (item as FeatureDto)?.OwningTeam,
            ["namedCycleTimes"] = new JsonArray([.. item.NamedCycleTimes.Select(named => new JsonObject { ["definitionId"] = named.DefinitionId, ["days"] = named.Days, ["endDate"] = Instant(named.EndDate) })]),
            ["forecasts"] = item is FeatureDto feature ? Forecasts(feature) : null,
        };

        private static JsonObject Forecasts(FeatureDto feature) => new()
        {
            ["dates"] = new JsonArray([.. feature.Forecasts.Select(date => new JsonObject { ["percentile"] = date.Probability })]),
            ["unitsWithoutForecast"] = new JsonArray([.. feature.TeamsWithoutForecast.Select(name => JsonValue.Create(name))]),
            ["outlookReasons"] = new JsonArray([.. feature.OutlookReasons.Select(reason => new JsonObject
            {
                ["kind"] = reason.Kind switch { "TeamHasNoForecast" => "UNIT_HAS_NO_FORECAST", "ItemHasNoWorkItems" => "ITEM_HAS_NO_WORK_ITEMS", _ => "ITEM_HAS_NO_CHILDREN" },
                ["count"] = reason.Count,
                ["names"] = new JsonArray([.. reason.Names.Select(name => JsonValue.Create(name))]),
                ["level"] = reason.Level,
            })]),
        };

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

        private static string? Instant(DateTime? moment)
            => moment is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) : null;

        private static string? DayText(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;
    }
}
