using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// Units on any level with items to measure, asked over GraphQL and over REST with no web host. The days are those of
    /// Zurich, Monday 21 to Wednesday 30 Sep 2026, and Saturday the 26th is a blackout day.
    /// </summary>
    public abstract class FlowMetricsAtThePortTest : GraphQlAtThePortTest
    {
        protected static readonly DateOnly FirstDay = new(2026, 9, 21);

        protected static readonly DateOnly LastDay = new(2026, 9, 30);

        private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true };

        protected Task GivenAccessRulesAreOnAndMetricsCanBeAsked(Action<IServiceCollection>? more = null, Action<IRequestExecutorBuilder>? moreSchema = null)
            => GivenAccessRulesAreOn(
                services =>
                {
                    services.AddFlowMetrics();
                    services.AddSingleton<ReconstructionMemo>();
                    services.AddForecasting();
                    services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
                    services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
                    more?.Invoke(services);
                },
                moreSchema);

        protected Task GivenABlackoutDay()
            => Seed(context => context.BlackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 9, 26), new DateOnly(2026, 9, 26), "Moving to the new office")));

        /// <summary>
        /// Three items closed in the range, one of them a Bug the forecast filter leaves out and one late in the evening of
        /// the day before in UTC; one still open and blocked; one closed in the ten days before.
        /// </summary>
        protected async Task<UnitId> GivenALeafUnitWithItems(int number)
        {
            var unit = await GivenAUnit(1, number);
            var estimate = await GivenEstimatesAreKept(unit);
            await Seed(context =>
            {
                var leafUnit = context.Teams.Single(stored => stored.Id == number);
                leafUnit.BlockedRuleSetJson = OneRule("workitem.tags", "blocked");
                leafUnit.ForecastFilterRuleSetJson = OneRule("workitem.type", "Bug");

                context.WorkItems.AddRange(ItemsOf(unit, "User Story", estimate).Select(item => new WorkItem(item, leafUnit) { Id = item.Id, CurrentStateEnteredAt = item.CurrentStateEnteredAt }));
            });

            return unit;
        }

        /// <summary>The same items as Features, two of them with work of a leaf unit in them.</summary>
        protected async Task<UnitId> GivenAnUpperUnitWithItems(int level, int number)
        {
            var unit = await GivenAUnit(level, number);
            var leafUnit = await GivenAUnit(1, 900 + number);
            var estimate = await GivenEstimatesAreKept(unit);
            await Seed(context =>
            {
                var upperUnit = context.Portfolios.Single(stored => stored.Id == number);
                upperUnit.BlockedRuleSetJson = OneRule("feature.tags", "blocked");
                var worksOnThem = context.Teams.Single(stored => stored.Id == leafUnit.Number);

                foreach (var (item, place) in ItemsOf(unit, "Epic", estimate).Select((item, place) => (item, place)))
                {
                    var feature = new Feature(item) { Id = item.Id, CurrentStateEnteredAt = item.CurrentStateEnteredAt, OwningTeam = place == 0 ? "Payments" : string.Empty };
                    if (place < 2)
                    {
                        feature.AddOrUpdateWorkForTeam(worksOnThem, 0, 5 + place);
                    }

                    feature.IsHeldBy(upperUnit);
                    context.Features.Add(feature);
                }
            });

            using var scope = TheHarness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await StoredItemHolders.GiveEachClaimedItemItsHolder(stored, [.. ItemsOf(unit, "Epic", estimate).Select(item => item.Id)], CancellationToken.None);

            return unit;
        }

        /// <summary>What REST answers for a unit, written the way GraphQL names it.</summary>
        protected JsonObject WhatRestAnswers(UnitId unit, DateOnly from, DateOnly to)
        {
            using var scope = TheHarness.NewScope();
            var (start, end) = (from.ToDateTime(TimeOnly.MinValue), to.ToDateTime(TimeOnly.MinValue));
            if (unit.Level.IsUpper)
            {
                var upper = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider));
                var throughput = Shown(upper.GetThroughput(unit.Number, start, end));
                return Answers(
                    PerDay(throughput),
                    PerDay(throughput),
                    PerDay(Shown(upper.GetArrivals(unit.Number, start, end))),
                    Shown(upper.GetThroughputInfo(unit.Number, start, end)),
                    Shown(upper.GetArrivalsInfo(unit.Number, start, end)));
            }

            var leaf = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider));
            return Answers(
                PerDay(Shown(leaf.GetThroughput(unit.Number, start, end))),
                PerDay(Shown(leaf.GetThroughput(unit.Number, start, end, "filtered"))),
                PerDay(Shown(leaf.GetArrivals(unit.Number, start, end))),
                Shown(leaf.GetThroughputInfo(unit.Number, start, end)),
                Shown(leaf.GetArrivalsInfo(unit.Number, start, end)));
        }

        /// <summary>An answer in one form whoever wrote it: items by id, fields by name, instants and numbers as one text each.</summary>
        protected static string InOneForm(JsonNode? answer) => OneForm(answer)?.ToJsonString(Readable) ?? "null";

        /// <summary>The codes a request was refused with, or nothing when it was answered.</summary>
        protected static string CodesIn(string answer)
            => JsonNode.Parse(answer)?["errors"] is JsonArray errors ? string.Join(", ", errors.Select(error => error?["extensions"]?["code"]?.GetValue<string>() ?? "no code")) : string.Empty;

        private static JsonNode? OneForm(JsonNode? node) => node switch
        {
            JsonObject fields => new JsonObject(fields.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => KeyValuePair.Create(field.Key, OneForm(field.Value)))),
            JsonArray { Count: > 0 } rows when rows[0] is JsonObject row && (row["id"] ?? row["definitionId"]) is not null
                => new JsonArray([.. rows.OrderBy(entry => (entry!["id"] ?? entry["definitionId"])!.GetValue<int>()).Select(OneForm)]),
            JsonArray rows => new JsonArray([.. rows.Select(OneForm)]),
            JsonValue value when value.GetValueKind() == JsonValueKind.Number => JsonValue.Create(decimal.Parse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture).ToString("0.######", CultureInfo.InvariantCulture)),
            JsonValue value when value.GetValueKind() == JsonValueKind.String && value.GetValue<string>() is { Length: > 10 } text && text[10] == 'T' && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, out var instant)
                => JsonValue.Create(instant.ToString("O", CultureInfo.InvariantCulture)),
            _ => node?.DeepClone(),
        };

        private static JsonObject Answers(JsonNode throughput, JsonNode filtered, JsonNode arrivals, ThroughputInfoDto throughputInfo, ArrivalsInfoDto arrivalsInfo) => new()
        {
            ["throughput"] = throughput,
            ["throughputFiltered"] = filtered.DeepClone(),
            ["throughputComparison"] = Total(throughputInfo.Total, throughputInfo.DailyAverage, throughputInfo.Comparison),
            ["arrivals"] = arrivals,
            ["arrivalsComparison"] = Total(arrivalsInfo.Total, arrivalsInfo.DailyAverage, arrivalsInfo.Comparison),
        };

        private static JsonObject PerDay<TItem>(RunChartDataDto<TItem> data)
            where TItem : RunChartWorkItemDto
        {
            var days = data.WorkItemsPerUnitOfTime.OrderBy(day => day.Key).Select(day => day.Value).ToList();
            return new JsonObject
            {
                ["total"] = data.Total,
                ["days"] = new JsonArray([.. days.Select(items => new JsonObject { ["itemIds"] = new JsonArray([.. items.Select(item => JsonValue.Create(item.Id))]) })]),
                ["items"] = new JsonArray([.. days.SelectMany(items => items).DistinctBy(item => item.Id).Select(Row)]),
                ["blackoutDays"] = new JsonArray([.. data.BlackoutDayIndices.Select(day => JsonValue.Create(day))]),
            };
        }

        private static JsonObject Row(RunChartWorkItemDto item) => new()
        {
            ["id"] = item.Id,
            ["referenceId"] = item.ReferenceId,
            ["name"] = item.Name,
            ["type"] = item.Type,
            ["state"] = item.State,
            ["stateCategory"] = item.StateCategory.ToString().ToUpperInvariant(),
            ["url"] = item.Url,
            ["parentReferenceId"] = item.ParentWorkItemReference,
            ["isFeature"] = item is PortfolioRunChartWorkItemDto,
            ["isBlocked"] = item.IsBlocked,
            ["startedDate"] = Instant(item.StartedDate),
            ["closedDate"] = Instant(item.ClosedDate),
            ["currentStateEnteredAt"] = Instant(item.CurrentStateEnteredAt),
            ["startedDay"] = Day(item.StartedDay),
            ["closedDay"] = Day(item.ClosedDay),
            ["currentStateEnteredDay"] = Day(item.CurrentStateEnteredDay),
            ["cycleTime"] = item.CycleTime,
            ["workItemAge"] = item.WorkItemAge,
            ["estimate"] = item.Estimate is { } estimate ? new JsonObject { ["value"] = estimate.Value, ["displayValue"] = estimate.DisplayValue, ["unit"] = estimate.Unit } : null,
            ["tags"] = new JsonArray([.. item.Tags.Select(tag => JsonValue.Create(tag))]),
            ["additionalFieldValues"] = new JsonArray([.. item.AdditionalFieldValues.Select(field => new JsonObject { ["definitionId"] = field.Key, ["value"] = field.Value })]),
            ["size"] = (item as PortfolioRunChartWorkItemDto)?.Size,
            ["owningUnitName"] = (item as PortfolioRunChartWorkItemDto)?.OwningTeam,
        };

        private static JsonObject Total(int total, double dailyAverage, InfoWidgetComparisonDto comparison) => new()
        {
            ["total"] = total,
            ["dailyAverage"] = dailyAverage,
            ["comparison"] = new JsonObject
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
            },
        };

        private static string? Instant(DateTime? moment)
            => moment is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) : null;

        private static string? Day(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;

        private static string OneRule(string field, string value)
            => WorkItemRuleSetJson.Serialize(new WorkItemRuleSet { Mode = WorkItemRuleSet.ModeOr, Conditions = [new WorkItemRuleCondition { FieldKey = field, Operator = RuleOperators.Contains, Value = value }] });

        private async Task<int> GivenEstimatesAreKept(UnitId unit)
        {
            var field = (unit.Level.ToNumber() * 1000) + unit.Number;
            await Seed(context =>
            {
                var connection = context.WorkTrackingSystemConnections.Single(stored => stored.Name == $"Connection of {NameOf(context, unit)}");
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = field, DisplayName = "Story Points", Reference = "customfield_10016" });
                var estimation = new EstimationBundle(field, "Points", false, []);
                if (unit.Level.IsUpper)
                {
                    connection.EstimationForPortfolios = estimation;
                }
                else
                {
                    connection.EstimationForTeams = estimation;
                }
            });

            return field;
        }

        private static string NameOf(LighthouseAppContext context, UnitId unit)
            => unit.Level.IsUpper ? context.Portfolios.Single(stored => stored.Id == unit.Number).Name : context.Teams.Single(stored => stored.Id == unit.Number).Name;

        private static List<WorkItemBase> ItemsOf(UnitId unit, string type, int estimate)
        {
            var place = (unit.Level.ToNumber() * 10000) + (unit.Number * 10);
            return
            [
                AnItem(place + 1, "Pay by card", type, At(18, 8), At(23, 9), estimate, "5", "checkout"),
                AnItem(place + 2, "Card number is cut off", "Bug", At(22, 8), At(23, 14), estimate, null),
                AnItem(place + 3, "Refund a payment", type, At(23, 8), At(28, 22, 30), estimate, "8"),
                AnItem(place + 4, "Pay by invoice", type, At(25, 7), null, estimate, "3", "blocked"),
                AnItem(place + 5, "Save a card", type, At(14, 8), At(17, 10), estimate, "2"),
            ];
        }

        private static WorkItemBase AnItem(int id, string name, string type, DateTime started, DateTime? closed, int estimateField, string? estimate, params string[] tags) => new()
        {
            Id = id,
            ReferenceId = $"PAY-{id}",
            ParentReferenceId = closed is null ? string.Empty : "PAY-1",
            Name = name,
            Type = type,
            State = closed is null ? "In Progress" : "Done",
            StateCategory = closed is null ? StateCategories.Doing : StateCategories.Done,
            Url = estimate is null ? null : $"https://tracker.example/PAY-{id}",
            Order = id.ToString(CultureInfo.InvariantCulture),
            CreatedDate = started.AddDays(-2),
            StartedDate = started,
            ClosedDate = closed,
            CurrentStateEnteredAt = closed ?? started,
            Tags = [.. tags],
            AdditionalFieldValues = new Dictionary<int, string?> { [estimateField] = estimate },
        };

        private static DateTime At(int dayOfSeptember, int hour, int minute = 0) => new(2026, 9, dayOfSeptember, hour, minute, 0, DateTimeKind.Utc);
    }
}
