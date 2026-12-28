using System.Globalization;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// A client asks a unit on any level where the time of its items went, how much of it was waiting and which items are
    /// blocked, and learns exactly what the REST addresses of that unit answer. Items go from In Progress through Review to
    /// Done, and the unit measures the way to Review as a Cycle Time of its own. On Sunday the 27th the open item was
    /// blocked, and on a leaf unit also one that finished since; nothing was blocked before the 25th.
    /// </summary>
    public class TimeAndBlockedOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private const int ToReview = 4;

        private const int NotADefinitionOfTheUnit = 99;

        private const string StateOpened = "In Progress";

        private static readonly DateOnly PastDay = new(2026, 9, 27);

        private const string RowFields =
            "id referenceId name type state stateCategory url parentReferenceId isBlocked blockedSince startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge estimate { value displayValue unit }";

        private const string StateFields =
            "states { state workflowOrder totalDays completedContributionDays ongoingContributionDays itemCount completedItemCount ongoingItemCount meanDays medianDays }";

        private const string EfficiencyFields = "flowEfficiency { isConfigured hasDataInScope efficiencyPercent totalDoingDays waitDays }";

        [TestCase(1, LeafUnitNumber, "2026-09-21", "2026-09-30")]
        [TestCase(3, UpperUnitNumber, "2026-09-21", "2026-09-30")]
        [TestCase(1, LeafUnitNumber, "2026-06-01", "2026-06-05")]
        [TestCase(3, UpperUnitNumber, "2026-06-01", "2026-06-05")]
        public async Task Time_per_state_flow_efficiency_and_blocked_counts_are_what_REST_answers(int level, int number, string from, string to)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);
            var (start, end) = (Day(from), Day(to));

            var answer = await WhenAsked(Alex, RangeQuestion(unit, start, end));

            Assert.That(InOneForm(Answered(answer, "flowMetrics")), Is.EqualTo(InOneForm(await WhatRestSaysOfTheRange(unit, start, end))), "WHAT: GraphQL and REST answer the same unit, range and choice differently. WHY: the charts move from one to the other and nobody may see another number, state or item. HOW: answer both from the same calculations, handing on the chosen items, the Cycle Time and the state.");
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task A_Cycle_Time_the_unit_does_not_have_measures_every_state_as_no_choice_does(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, RangeField(FirstDay, LastDay, $"timePerState(definitionId: {NotADefinitionOfTheUnit}) {{ {StateFields} }}"))} }}");

            var everyState = new JsonObject { ["timePerState"] = States(await Rest(unit, leaf => Shown(leaf.GetCumulativeStateTime(number, Start(FirstDay), Start(LastDay))), upper => Shown(upper.GetCumulativeStateTime(number, Start(FirstDay), Start(LastDay))))) };
            Assert.That(InOneForm(Answered(answer, "flowMetrics")), Is.EqualTo(InOneForm(everyState)), "WHAT: a Cycle Time that was removed meanwhile does not measure every state. WHY: the chart shows all states then today, and a refusal or an empty chart would be a change. HOW: hand the definition asked for to the calculation as REST does.");
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task A_unit_without_waiting_states_says_that_flow_efficiency_is_not_set_up(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number, waitingStates: []);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, RangeField(FirstDay, LastDay, EfficiencyFields))} }}");

            var rest = Efficiency(await Rest(unit, leaf => Shown(leaf.GetFlowEfficiencyInfo(number, Start(FirstDay), Start(LastDay))), upper => Shown(upper.GetFlowEfficiencyInfo(number, Start(FirstDay), Start(LastDay)))));
            Assert.That(InOneForm(Answered(answer, "flowMetrics")["flowEfficiency"]), Is.EqualTo(InOneForm(rest)), "WHAT: a unit with no waiting states is not told apart from one whose items never waited. WHY: the tile would claim 100 % where it asks to be set up. HOW: answer isConfigured as REST does.");
        }

        [TestCase(1, LeafUnitNumber, "2026-09-27")]
        [TestCase(3, UpperUnitNumber, "2026-09-27")]
        [TestCase(1, LeafUnitNumber, null)]
        [TestCase(3, UpperUnitNumber, null)]
        public async Task The_blocked_items_of_a_day_are_what_REST_answers_with_ages_as_of_today(int level, int number, string? asked)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);

            var day = asked is null ? Today() : Day(asked);

            var answer = await WhenAsked(Alex, DayQuestion(unit, day));

            var rest = await WhatRestSaysOfTheDay(unit, day);
            var stillOpen = rest["blockedItems"]!.AsArray().Single(row => row!["closedDate"] is null)!;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(asked is null && stillOpen["blockedSince"] is null, Is.False, "Today REST must say since when the open item is blocked, or a dropped value goes unnoticed.");
                Assert.That(stillOpen["workItemAge"]!.GetValue<int>(), Is.GreaterThan(3), "The item still open must be older today than on the past day, or a wrong age goes unnoticed.");
                Assert.That(InOneForm(Answered(answer, "flowMetricsOn")), Is.EqualTo(InOneForm(rest)), "WHAT: the blocked items of a day differ from REST. WHY: the list behind a bar must hold the items blocked on that day, blocked since as recorded and as old as they are today. HOW: build the rows from the blocked history of the asked day and the rows REST reads.");
            }
        }

        [Test]
        public async Task A_day_before_anything_was_blocked_lists_no_item_although_one_is_blocked_now()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(3, UpperUnitNumber);

            var answer = await WhenAsked(Alex, DayQuestion(unit, FirstDay));

            var nothing = new JsonObject { ["blockedItems"] = new JsonArray() };
            Assert.That(InOneForm(Answered(answer, "flowMetricsOn")), Is.EqualTo(InOneForm(nothing)), "WHAT: items are listed for a day on which none was blocked. WHY: the list behind a bar would show what is blocked now as if it had been then. HOW: ask the blocked history about the day of the field.");
        }

        [Test]
        public async Task Somebody_who_may_only_read_is_answered_the_sample_the_charts_are_tested_with()
        {
            await GivenMetricsCanBeAsked();
            var leafUnit = await GivenTheUnit(1, LeafUnitNumber);
            var upperUnit = await GivenTheUnit(3, UpperUnitNumber);
            await GivenInesMayRead(leafUnit);
            await GivenInesMayRead(upperUnit);

            var answered = new JsonObject();
            foreach (var (name, unit) in new[] { ("leafUnit", leafUnit), ("upperUnit", upperUnit) })
            {
                answered[name] = new JsonObject
                {
                    ["flowMetrics"] = Answered(await WhenAsked(Ines, RangeQuestion(unit, FirstDay, LastDay)), "flowMetrics"),
                    ["flowMetricsOn"] = Answered(await WhenAsked(Ines, DayQuestion(unit, PastDay)), "flowMetricsOn"),
                };
            }

            Assert.That(InOneForm(answered), Is.EqualTo(InOneForm(TheCommittedSample())), "WHAT: the answers differ from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, values and formats of the sample, or change the sample together with the frontend.");
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task The_time_in_a_state_without_a_name_is_an_invalid_request(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, RangeField(FirstDay, LastDay, "timeInState(state: \"  \") { items { days } }"))} }}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("invalid-request"), $"WHAT: a question for no state was answered {Short(answer)}. WHY: an empty list would read as no time spent. HOW: refuse it with the code invalid-request.");
                Assert.That(answer, Does.Not.Contain("\"days\""));
            }
        }

        [Test]
        public async Task A_range_that_starts_after_its_end_is_an_invalid_request_for_time_and_blocked_counts()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(1, LeafUnitNumber);

            var answer = await WhenAsked(Alex, RangeQuestion(unit, LastDay, FirstDay));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("invalid-request"), $"WHAT: a range from 30 Sep to 21 Sep was answered {Short(answer)}. WHY: empty charts would read as no time spent and nothing blocked. HOW: put these fields under the range that is refused.");
                Assert.That(JsonNode.Parse(answer)?["data"]?["unit"]?["flowMetrics"], Is.Null);
            }
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task Somebody_without_the_right_learns_no_time_and_no_blocked_item(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);

            var range = await WhenAsked(Ines, RangeQuestion(unit, FirstDay, LastDay));
            var day = await WhenAsked(Ines, DayQuestion(unit, PastDay));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(range), Is.EqualTo("not-allowed"), $"WHAT: Ines asked for time and blocked counts of a unit she may not read and was answered {Short(range)}. WHY: its numbers are for its readers only. HOW: keep the fields below the guarded range.");
                Assert.That(CodesIn(day), Is.EqualTo("not-allowed"), $"WHAT: Ines asked for blocked items of a unit she may not read and was answered {Short(day)}. WHY: its items are for its readers only. HOW: keep the field below the guarded day.");
                Assert.That(range + day, Does.Not.Contain("PAY-"));
            }
        }

        [TestCase(1, UpperUnitNumber)]
        [TestCase(3, LeafUnitNumber)]
        public async Task A_unit_number_that_is_not_on_the_named_level_is_not_found_without_a_number(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            await GivenTheUnit(1, LeafUnitNumber);
            await GivenTheUnit(3, UpperUnitNumber);
            var asked = $"{{ unit(level: {level}, number: {number}) {{ {RangeField(FirstDay, LastDay, $"timePerState {{ {StateFields} }} blockedCounts {{ recordedAt blockedCount }}")} }} }}";

            var answer = await WhenAsked(Alex, asked);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("not-found"), $"WHAT: Alex asked for time and blocked counts of unit {number} of level {level}, which only the other level has, and was answered {Short(answer)}. WHY: the numbers of another unit, or zeros, would mislead. HOW: keep the fields below the unit of the named level.");
                Assert.That(answer, Does.Not.Contain("totalDays\":").And.Not.Contain("blockedCount\":"));
            }
        }

        private DateOnly Today()
        {
            using var scope = TheHarness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ILighthouseClock>().Today;
        }

        private Task GivenMetricsCanBeAsked() => GivenAccessRulesAreOnAndMetricsCanBeAsked();

        private async Task<UnitId> GivenTheUnit(int level, int number, List<string>? waitingStates = null)
        {
            var unit = level == 1 ? await GivenALeafUnitWithItems(number) : await GivenAnUpperUnitWithItems(level, number);
            var place = (unit.Level.ToNumber() * 10000) + (unit.Number * 10);
            var (finishedSince, stillOpen) = (place + 3, place + 4);
            await Seed(context =>
            {
                Unit stored = unit.Level.IsUpper ? context.Portfolios.Single(entry => entry.Id == number) : context.Teams.Single(entry => entry.Id == number);
                stored.DoingStates = [StateOpened, "Review"];
                stored.WaitStates = waitingStates ?? ["Review"];
                stored.CycleTimeDefinitions = [new CycleTimeDefinition { Id = ToReview, Name = "To Review", StartState = StateOpened, EndState = "Review" }];

                WorkItemBase waiting = unit.Level.IsUpper ? context.Features.Single(item => item.Id == stillOpen) : context.WorkItems.Single(item => item.Id == stillOpen);
                (waiting.State, waiting.CurrentStateEnteredAt) = ("Review", At(29, 8));

                foreach (var (recordedOn, count) in new[] { (18, 1), (24, 2), (27, 2), (29, 1) })
                {
                    context.BlockedCountSnapshots.Add(new BlockedCountSnapshot { OwnerId = number, OwnerType = StoredUnitKind.OwnerTypeOf(unit), RecordedAt = new DateOnly(2026, 9, recordedOn), BlockedCount = count });
                }

                (int Item, DateTime From, DateTime? Until)[] spells = [(finishedSince, At(26, 7), At(27, 20)), (stillOpen, At(25, 7), null)];
                foreach (var (item, entered, left) in spells)
                {
                    if (unit.Level.IsUpper)
                    {
                        context.FeatureBlockedTransitions.Add(new FeatureBlockedTransition { FeatureId = item, PortfolioId = number, PortfolioLevelId = unit.Level.ToNumber(), EnteredAt = entered, LeftAt = left });
                    }
                    else
                    {
                        context.WorkItemBlockedTransitions.Add(new WorkItemBlockedTransition { WorkItemId = item, EnteredAt = entered, LeftAt = left });
                    }
                }
            });

            await Seed(context =>
            {
                if (unit.Level.IsUpper)
                {
                    context.FeatureStateTransitions.AddRange(context.Features.ToList().SelectMany(WayOf).Select(step => new FeatureStateTransition { FeatureId = step.Item, FromState = step.From, ToState = step.To, TransitionedAt = step.At }));
                }
                else
                {
                    context.WorkItemStateTransitions.AddRange(context.WorkItems.ToList().SelectMany(WayOf).Select(step => new WorkItemStateTransition { WorkItemId = step.Item, FromState = step.From, ToState = step.To, TransitionedAt = step.At }));
                }
            });

            return unit;
        }

        /// <summary>Every item went into Review a day after it was started and closed from there; the one still open did so on the 29th.</summary>
        private static IEnumerable<(int Item, string From, string To, DateTime At)> WayOf(WorkItemBase item)
        {
            var started = item.StartedDate!.Value;
            yield return (item.Id, "To Do", StateOpened, started);
            yield return (item.Id, StateOpened, "Review", item.ClosedDate is null ? item.CurrentStateEnteredAt!.Value : started.AddDays(1));
            if (item.ClosedDate is { } closed)
            {
                yield return (item.Id, "Review", "Done", closed);
            }
        }

        private static int[] ChosenItems(UnitId unit)
        {
            var place = (unit.Level.ToNumber() * 10000) + (unit.Number * 10);
            return [place + 1, place + 4];
        }

        private static string RangeQuestion(UnitId unit, DateOnly from, DateOnly to)
        {
            var chosen = string.Join(", ", ChosenItems(unit));
            var asked = $$"""
                timePerState { {{StateFields}} }
                timePerStateChosen: timePerState(itemIds: [{{chosen}}]) { {{StateFields}} }
                timePerStateToReview: timePerState(definitionId: {{ToReview}}) { {{StateFields}} }
                timeInState(state: "{{StateOpened}}") { state items { item { id referenceId name type state stateCategory url } days } }
                timeInStateChosen: timeInState(state: "{{StateOpened}}", itemIds: [{{chosen}}]) { state items { item { id referenceId name type state stateCategory url } days } }
                timePerStateCandidates { workItemId referenceId title workItemType }
                {{EfficiencyFields}}
                blockedCounts { recordedAt blockedCount }
                """;
            return $"{{ {UnitField(unit, RangeField(from, to, asked))} }}";
        }

        private static string DayQuestion(UnitId unit, DateOnly day)
            => $"{{ {UnitField(unit, $"flowMetricsOn(day: \"{day:yyyy-MM-dd}\") {{ blockedItems {{ {RowFields} }} }}")} }}";

        private static string UnitField(UnitId unit, string asked) => $"unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ {asked} }}";

        private static string RangeField(DateOnly from, DateOnly to, string asked) => $"flowMetrics(from: \"{from:yyyy-MM-dd}\", to: \"{to:yyyy-MM-dd}\") {{ {asked} }}";

        private static string Short(string answer) => answer.Length > 400 ? $"{answer[..400]}..." : answer;

        private static DateTime At(int dayOfSeptember, int hour) => new(2026, 9, dayOfSeptember, hour, 0, 0, DateTimeKind.Utc);

        private static DateOnly Day(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static DateTime Start(DateOnly day) => day.ToDateTime(TimeOnly.MinValue);

        private static JsonNode Answered(string answer, string entry)
        {
            var found = JsonNode.Parse(answer)?["data"]?["unit"]?[entry];
            Assert.That(found, Is.Not.Null, $"WHAT: time per state, flow efficiency and blocked items of a unit the caller may read were answered {Short(answer)}. WHY: its readers see where the time goes and what is blocked. HOW: answer timePerState, timeInState, timePerStateCandidates, flowEfficiency and blockedCounts of the range and blockedItems of the day, with every field asked for.");
            return found!.DeepClone();
        }

        private static JsonNode TheCommittedSample() => JsonNode.Parse(File.ReadAllText(SamplePath()))!;

        private static string SamplePath()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "flow-metrics", "samples", "time-and-blocked-answers.json");
        }

        private async Task<T> Rest<T>(UnitId unit, Func<TeamMetricsController, T> leaf, Func<PortfolioMetricsController, T> upper)
        {
            await Task.CompletedTask;
            using var scope = TheHarness.NewScope();
            var openToReader = OpenToTheReader.EveryUnitOf(scope.ServiceProvider);
            var context = new ControllerContext { HttpContext = new DefaultHttpContext() };
            if (unit.Level.IsUpper)
            {
                var upperController = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, openToReader);
                upperController.ControllerContext = context;
                return upper(upperController);
            }

            var leafController = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, openToReader);
            leafController.ControllerContext = context;
            return leaf(leafController);
        }

        private async Task<JsonObject> WhatRestSaysOfTheRange(UnitId unit, DateOnly from, DateOnly to)
        {
            var (number, start, end, chosen) = (unit.Number, Start(from), Start(to), ChosenItems(unit));

            return await Rest(
                unit,
                leaf => RangeAnswers(
                    Shown(leaf.GetCumulativeStateTime(number, start, end)),
                    Shown(leaf.GetCumulativeStateTime(number, start, end, chosen)),
                    Shown(leaf.GetCumulativeStateTime(number, start, end, null, ToReview)),
                    Shown(leaf.GetCumulativeStateTimeItems(number, StateOpened, start, end)),
                    Shown(leaf.GetCumulativeStateTimeItems(number, StateOpened, start, end, chosen)),
                    Shown(leaf.GetCumulativeStateTimeCandidates(number, start, end)),
                    Shown(leaf.GetFlowEfficiencyInfo(number, start, end)),
                    Shown(leaf.GetBlockedCountHistory(number, start, end))),
                upper => RangeAnswers(
                    Shown(upper.GetCumulativeStateTime(number, start, end)),
                    Shown(upper.GetCumulativeStateTime(number, start, end, chosen)),
                    Shown(upper.GetCumulativeStateTime(number, start, end, null, ToReview)),
                    Shown(upper.GetCumulativeStateTimeItems(number, StateOpened, start, end)),
                    Shown(upper.GetCumulativeStateTimeItems(number, StateOpened, start, end, chosen)),
                    Shown(upper.GetCumulativeStateTimeCandidates(number, start, end)),
                    Shown(upper.GetFlowEfficiencyInfo(number, start, end)),
                    Shown(upper.GetBlockedCountHistory(number, start, end))));
        }

        private async Task<JsonObject> WhatRestSaysOfTheDay(UnitId unit, DateOnly day)
        {
            var items = await Rest(
                unit,
                leaf => Shown(leaf.GetBlockedItemsAtDate(unit.Number, Start(day))).ToList(),
                upper => Shown(upper.GetBlockedItemsAtDate(unit.Number, Start(day))).ToList());

            return new JsonObject { ["blockedItems"] = new JsonArray([.. items.Select(Row)]) };
        }

        private static JsonObject RangeAnswers(
            CumulativeStateTimeDto all,
            CumulativeStateTimeDto chosen,
            CumulativeStateTimeDto toReview,
            CumulativeStateTimeItemsDto inState,
            CumulativeStateTimeItemsDto inStateChosen,
            CumulativeStateTimeCandidatesDto candidates,
            FlowEfficiencyInfoDto efficiency,
            IEnumerable<BlockedCountSnapshotDto> counts) => new()
            {
                ["timePerState"] = States(all),
                ["timePerStateChosen"] = States(chosen),
                ["timePerStateToReview"] = States(toReview),
                ["timeInState"] = InState(inState),
                ["timeInStateChosen"] = InState(inStateChosen),
                ["timePerStateCandidates"] = new JsonArray([.. candidates.Items.Select(item => new JsonObject { ["workItemId"] = item.WorkItemId, ["referenceId"] = item.ReferenceId, ["title"] = item.Title, ["workItemType"] = item.WorkItemType })]),
                ["flowEfficiency"] = Efficiency(efficiency),
                ["blockedCounts"] = new JsonArray([.. counts.Select(count => new JsonObject { ["recordedAt"] = count.RecordedAt, ["blockedCount"] = count.BlockedCount })]),
            };

        private static JsonObject States(CumulativeStateTimeDto time) => new()
        {
            ["states"] = new JsonArray([.. time.States.Select(state => new JsonObject
            {
                ["state"] = state.State,
                ["workflowOrder"] = state.WorkflowOrder,
                ["totalDays"] = state.TotalDays,
                ["completedContributionDays"] = state.CompletedContributionDays,
                ["ongoingContributionDays"] = state.OngoingContributionDays,
                ["itemCount"] = state.ItemCount,
                ["completedItemCount"] = state.CompletedItemCount,
                ["ongoingItemCount"] = state.OngoingItemCount,
                ["meanDays"] = state.MeanDays,
                ["medianDays"] = state.MedianDays,
            })]),
        };

        private static JsonObject InState(CumulativeStateTimeItemsDto inState) => new()
        {
            ["state"] = inState.State,
            ["items"] = new JsonArray([.. inState.Items.Select(item => new JsonObject
            {
                ["item"] = new JsonObject
                {
                    ["id"] = item.WorkItemId,
                    ["referenceId"] = item.ReferenceId,
                    ["name"] = item.Title,
                    ["type"] = item.Type,
                    ["state"] = item.State,
                    ["stateCategory"] = item.StateCategory.ToUpperInvariant(),
                    ["url"] = item.Url,
                },
                ["days"] = item.DaysContributed,
            })]),
        };

        private static JsonObject Efficiency(FlowEfficiencyInfoDto efficiency) => new()
        {
            ["isConfigured"] = efficiency.IsConfigured,
            ["hasDataInScope"] = efficiency.HasDataInScope,
            ["efficiencyPercent"] = efficiency.EfficiencyPercent,
            ["totalDoingDays"] = efficiency.TotalDoingDays,
            ["waitDays"] = efficiency.WaitDays,
        };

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
            ["isBlocked"] = item.IsBlocked,
            ["blockedSince"] = Instant(item.BlockedSince),
            ["startedDate"] = Instant(item.StartedDate),
            ["closedDate"] = Instant(item.ClosedDate),
            ["currentStateEnteredAt"] = Instant(item.CurrentStateEnteredAt),
            ["startedDay"] = DayText(item.StartedDay),
            ["closedDay"] = DayText(item.ClosedDay),
            ["currentStateEnteredDay"] = DayText(item.CurrentStateEnteredDay),
            ["cycleTime"] = item.CycleTime,
            ["workItemAge"] = item.WorkItemAge,
            ["estimate"] = item.Estimate is { } estimate ? new JsonObject { ["value"] = estimate.Value, ["displayValue"] = estimate.DisplayValue, ["unit"] = estimate.Unit } : null,
        };

        private static string? Instant(DateTime? moment)
            => moment is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) : null;

        private static string? DayText(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;
    }
}
