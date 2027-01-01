using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi;
using Moq;
using AdoWorkItem = Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models.WorkItem;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// The same items with the same moves, kept once in Azure DevOps and once as cards, read by two units with the same states.
    /// Every item is written down once here and turned into both forms. The days are those of Zurich, two hours ahead of UTC.
    /// </summary>
    [TestFixture]
    public partial class TheSameNumbersAsAzureDevOpsTest : CardRepositoriesAtThePortTest
    {
        private const int ReadsAzureDevOps = 51;

        private const int ReadsCards = 52;

        /// <summary>The state of a removed item in Azure DevOps. A workflow file could list it too, but the one of these cards does not.</summary>
        private const string Removed = "Removed";

        /// <summary>Azure DevOps sends no more revisions than this in one answer.</summary>
        private const int MostRevisionsInOneAnswer = 200;

        private static readonly DateTimeOffset Today = new(2026, 10, 2, 7, 0, 0, TimeSpan.Zero);

        private static readonly Item[] ItemsBothSidesTellAlike =
        [
            new("Straight through", "Backlog 2026-09-01T08:15:30.250", "Implementation 2026-09-14T09:10:20.480", "Verification 2026-09-15T13:00:00.900", "Done 2026-09-16T15:45:10.730"),
            new("Sent back and started again", "Backlog 2026-09-01T08:16:00.100", "Implementation 2026-09-14T08:00:12.300", "Next 2026-09-15T10:20:30.600", "Implementation 2026-09-17T07:30:05.200", "Done 2026-09-18T12:00:59.999"),
            new("Reopened after it was done", "Next 2026-09-02T09:00:00.000", "Implementation 2026-09-15T06:30:00.010", "Done 2026-09-16T14:00:00.500", "Verification 2026-09-21T08:00:00.750", "Done 2026-09-22T09:30:45.125"),
            new("Taken and put back within a minute", "Next 2026-09-02T09:05:00.000", "Implementation 2026-09-17T09:05:05.300", "Next 2026-09-17T09:05:40.700", "Done 2026-09-18T10:00:00.400"),
            new("Started and finished around midnight", "Next 2026-09-03T09:00:00.000", "Implementation 2026-09-16T21:59:59.700", "Done 2026-09-17T22:00:00.300"),
            new("Created in progress and still open", "Implementation 2026-09-17T23:59:59.900", "Verification 2026-09-19T08:00:00.600"),
        ];

        private static readonly string[] NumbersOfTheseItems =
        [
            "Reopened after it was done | Done | 2026-09-15 to 2026-09-22 | Cycle Time 8",
            "Sent back and started again | Done | 2026-09-17 to 2026-09-18 | Cycle Time 2",
            "Started and finished around midnight | Done | 2026-09-16 to 2026-09-18 | Cycle Time 3",
            "Straight through | Done | 2026-09-14 to 2026-09-16 | Cycle Time 3",
            "Taken and put back within a minute | Done | 2026-09-18 to 2026-09-18 | Cycle Time 1",
            "Created in progress and still open | Build | since 2026-09-18 | Age 8",
            "Throughput from 2026-09-14: 0 0 1 0 3 0 0 0 1 0 0 0",
            "WIP from 2026-09-14: 1 2 2 3 2 2 2 2 1 1 1 1",
        ];

        private static readonly Difference[] DifferencesWithAReason =
        [
            new(
                "These cards are written the way cards copied from Azure DevOps are, with times in whole seconds. Two moves in the same second then have the same time, and the second one does not count as going back. A card with fractions of a second would not differ.",
                new("Taken and put back within a second", "Next 2026-09-02T09:00:00.000", "Implementation 2026-09-14T10:00:00.200", "Next 2026-09-14T10:00:00.800", "Done 2026-09-16T10:00:00.000"),
                InAzureDevOps: "Taken and put back within a second | Done | 2026-09-16 to 2026-09-16 | Cycle Time 1",
                InCards: "Taken and put back within a second | Done | 2026-09-14 to 2026-09-16 | Cycle Time 3"),
            new(
                "The workflow of these cards has no state for removed items, so the card does not hold that the item was removed, and it does not start again. A workflow with such a state would not differ.",
                new("Removed by mistake and brought back", "Next 2026-09-02T09:00:00.000", "Implementation 2026-09-14T09:00:00.000", $"{Removed} 2026-09-15T09:00:00.000", "Implementation 2026-09-17T09:00:00.000", "Done 2026-09-18T09:00:00.000"),
                InAzureDevOps: "Removed by mistake and brought back | Done | 2026-09-17 to 2026-09-18 | Cycle Time 2",
                InCards: "Removed by mistake and brought back | Done | 2026-09-14 to 2026-09-18 | Cycle Time 5"),
            new(
                "Azure DevOps is asked only for work finished in the last 365 days, which the unit is set to. Cards are always read in full.",
                new("Finished more than a year ago", "Next 2025-09-01T09:00:00.000", "Implementation 2025-09-15T09:00:00.000", "Done 2025-09-17T09:00:00.000"),
                InAzureDevOps: null,
                InCards: "Finished more than a year ago | Done | 2025-09-15 to 2025-09-17 | Cycle Time 3"),
        ];

        [Test]
        public async Task The_same_items_have_the_same_numbers_whether_they_are_read_from_Azure_DevOps_or_from_cards()
        {
            await GivenTwoUnitsWithTheSameStatesReading(ItemsBothSidesTellAlike);

            var fromAzureDevOps = await WhenTheNumbersAreAsked(ReadsAzureDevOps, "2026-09-14", "2026-09-25");
            var fromCards = await WhenTheNumbersAreAsked(ReadsCards, "2026-09-14", "2026-09-25");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(fromAzureDevOps, Is.EqualTo(NumbersOfTheseItems),
                "WHAT: the unit on Azure DevOps shows other dates, Cycle Times, Throughput or WIP than its items have. WHY: these are the numbers the cards are compared with. HOW: count from the last start that was not a return from done, in the days of the installation.");
            Assert.That(fromCards, Is.EqualTo(NumbersOfTheseItems),
                "WHAT: the unit on cards shows other dates, Cycle Times, Throughput or WIP than the one on Azure DevOps. WHY: whoever moves their work into cards must not see another history of it. HOW: date the moves of a card by the rule every tracker uses, and read its times as UTC, with every part that is written.");
        }

        [Test]
        public async Task Each_item_whose_numbers_differ_has_a_reason()
        {
            await GivenTwoUnitsWithTheSameStatesReading([.. DifferencesWithAReason.Select(difference => difference.Item)]);

            var fromAzureDevOps = await WhenTheNumbersAreAsked(ReadsAzureDevOps, "2025-09-01", "2026-09-25");
            var fromCards = await WhenTheNumbersAreAsked(ReadsCards, "2025-09-01", "2026-09-25");

            using var _ = Assert.EnterMultipleScope();
            foreach (var (reason, item, inAzureDevOps, inCards) in DifferencesWithAReason)
            {
                Assert.That((LineOf(item, fromAzureDevOps), LineOf(item, fromCards)), Is.EqualTo((inAzureDevOps, inCards)),
                    $"WHAT: '{item.Title}' does not differ in the known way. WHY: a difference is only acceptable while its reason holds: {reason} HOW: if the two now agree, move the item to those both sides tell alike; if they differ in another way, find out why.");
            }
        }

        // --- Given ---

        private async Task GivenTwoUnitsWithTheSameStatesReading(Item[] items)
        {
            var azureDevOps = AnAzureDevOpsWith(items);
            await GivenLighthouseRuns(withTheTrackerOffered: true, services =>
            {
                services.AddFlowMetrics();
                services.AddSingleton<ReconstructionMemo>();
                services.AddScoped<IAzureDevOpsWorkTrackingConnector>(_ => azureDevOps);
            });
            await GivenConnections(AConnection(61, "Azure DevOps", WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsPat));

            await GivenAUnitReading(61, AzureDevOpsOrganisation.TheTeamsFilter, ReadsAzureDevOps);
            await GivenAUnitReading(await GivenAConnectionTo(ARepositoryWith(items)), number: ReadsCards);
            await GivenBothUnitsShowImplementationAndVerificationAsBuild();

            await GivenTheUnitWasRefreshed(ReadsAzureDevOps);
            await GivenTheUnitWasRefreshed(ReadsCards);
        }

        private Task GivenBothUnitsShowImplementationAndVerificationAsBuild()
            => Seed(context =>
            {
                foreach (var unit in context.Teams.Where(one => one.Id == ReadsAzureDevOps || one.Id == ReadsCards))
                {
                    unit.StateMappings = [new StateMapping { Name = "Build", States = ["Implementation", "Verification"] }];
                    unit.DoingStates = ["Build"];
                }
            });

        // --- When ---

        /// <summary>What the charts of a unit show: a line for each finished item, for each open one, and for each chart that counts by day.</summary>
        private async Task<string[]> WhenTheNumbersAreAsked(int unit, string from, string to)
        {
            var answer = await WhenAsked(Alex,
                $$"""
                {
                  unit(level: 1, number: {{unit}}) {
                    flowMetrics(from: "{{from}}", to: "{{to}}") {
                      cycleTimes { items { name state startedDay closedDay cycleTime } }
                      throughput { days { itemIds } }
                      workInProgress { days { itemIds } }
                    }
                    flowMetricsOn(day: "{{to}}") { itemsInProgress { name state startedDay workItemAge } }
                  }
                }
                """);
            var shown = JsonNode.Parse(answer)?["data"]?["unit"];
            Assert.That(shown, Is.Not.Null, $"The numbers of the unit were not answered: {answer}");

            var range = shown!["flowMetrics"]!;
            return
            [
                .. range["cycleTimes"]!["items"]!.AsArray().Select(item => $"{item!["name"]} | {item["state"]} | {item["startedDay"]} to {item["closedDay"]} | Cycle Time {item["cycleTime"]}").Order(StringComparer.Ordinal),
                .. shown["flowMetricsOn"]!["itemsInProgress"]!.AsArray().Select(item => $"{item!["name"]} | {item["state"]} | since {item["startedDay"]} | Age {item["workItemAge"]}").Order(StringComparer.Ordinal),
                $"Throughput from {from}: {ItemsPerDayIn(range["throughput"]!)}",
                $"WIP from {from}: {ItemsPerDayIn(range["workInProgress"]!)}",
            ];
        }

        private static string ItemsPerDayIn(JsonNode chart) => string.Join(' ', chart["days"]!.AsArray().Select(day => day!["itemIds"]!.AsArray().Count));

        private static string? LineOf(Item item, string[] numbers) => numbers.SingleOrDefault(line => line.StartsWith($"{item.Title} |", StringComparison.Ordinal));

        // --- The items as cards ---

        /// <summary>The times are written in whole seconds, as in cards copied from Azure DevOps, although a card may hold fractions.</summary>
        private CardRepository ARepositoryWith(Item[] items)
        {
            var repository = Repositories.Add("backlog").Commit(FeaturesFile, CardRepository.FeaturesWorkflow);
            foreach (var (number, item) in items.Index())
            {
                var moves = MovesOnACard(item);
                repository.CommitCard($"LH1-{number + 1}", item.Title, moves[^1].State.ToLowerInvariant(),
                    [.. moves.Select(move => $"{move.State.ToLowerInvariant()} {move.At.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}")]);
            }

            return repository;
        }

        /// <summary>A move to a state that the workflow of these cards does not list is left out, and so is one that then leads to the state the card is in already.</summary>
        private static List<Move> MovesOnACard(Item item)
        {
            List<Move> moves = [];
            foreach (var move in item.Moves.Where(move => move.State != Removed && move.State != moves.LastOrDefault()?.State))
            {
                moves.Add(move);
            }

            return moves;
        }

        // --- The items in Azure DevOps ---

        /// <summary>The real connector. Only the answers of the server are made up, and a query that limits the closed date is answered with that limit, and the revisions come in parts.</summary>
        private static RecordedAzureDevOpsConnector AnAzureDevOpsWith(Item[] items)
        {
            var organisation = new AzureDevOpsOrganisation([]);
            var server = Mock.Get(organisation.Client);
            server
                .Setup(client => client.QueryByWiqlAsync(It.IsAny<Wiql>(), It.IsAny<bool?>(), It.IsAny<int?>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Wiql wiql, bool? _, int? _, object _, CancellationToken _) => new WorkItemQueryResult
                {
                    WorkItems = [.. items.Index().Where(entry => IsAskedFor(entry.Item, wiql.Query)).Select(entry => new WorkItemReference { Id = entry.Index + 1 })],
                });
            server
                .Setup(client => client.GetWorkItemsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<IEnumerable<string>>(), It.IsAny<DateTime?>(), It.IsAny<WorkItemExpand?>(), It.IsAny<WorkItemErrorPolicy?>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IEnumerable<int> ids, IEnumerable<string> _, DateTime? _, WorkItemExpand? _, WorkItemErrorPolicy? _, object _, CancellationToken _) => [.. ids.Select(id => InAzureDevOps(id, items[id - 1]))]);
            server
                .Setup(client => client.GetRevisionsAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<WorkItemExpand?>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int id, int? top, int? skip, WorkItemExpand? _, object _, CancellationToken _) => [.. items[id - 1].Moves.Skip(skip ?? 0).Take(Math.Min(top ?? MostRevisionsInOneAnswer, MostRevisionsInOneAnswer)).Select(move => ARevision(id, move))]);

            return new RecordedAzureDevOpsConnector(organisation.Client, timeProvider: new FakeTimeProvider(Today));
        }

        private static bool IsAskedFor(Item item, string query)
        {
            var limit = EarliestClosedDate().Match(query);
            return !limit.Success
                || item.Moves[^1].State != "Done"
                || item.Moves[^1].At >= DateTime.ParseExact(limit.Groups["day"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static AdoWorkItem InAzureDevOps(int id, Item item)
        {
            var held = ARevision(id, item.Moves[^1]);
            held.Fields[AzureDevOpsFieldNames.Id] = id;
            held.Fields[AzureDevOpsFieldNames.Title] = item.Title;
            held.Fields[AzureDevOpsFieldNames.WorkItemType] = "User Story";
            held.Fields[AzureDevOpsFieldNames.CreatedDate] = item.Moves[0].At;
            held.Links = new ReferenceLinks();
            held.Links.AddLink(AzureDevOpsFieldNames.UrlPropertyName, $"https://dev.azure.com/lighthouse-test/_workitems/edit/{id}");
            return held;
        }

        private static AdoWorkItem ARevision(int id, Move move) => new()
        {
            Id = id,
            Fields = new Dictionary<string, object>
            {
                [AzureDevOpsFieldNames.State] = move.State,
                [AzureDevOpsFieldNames.ChangedDate] = move.At,
            },
        };

        [GeneratedRegex(@"\[Microsoft\.VSTS\.Common\.ClosedDate\] >= '(?<day>[0-9-]{10})'", RegexOptions.CultureInvariant)]
        private static partial Regex EarliestClosedDate();

        /// <summary>A state an item came into, and when in UTC.</summary>
        private sealed record Move(string State, DateTime At)
        {
            public static Move From(string written)
            {
                var parts = written.Split(' ');
                return new Move(parts[0], DateTime.ParseExact(parts[1], "yyyy-MM-dd'T'HH:mm:ss.fff", CultureInfo.InvariantCulture));
            }
        }

        private sealed class Item(string title, params string[] moves)
        {
            public string Title { get; } = title;

            public Move[] Moves { get; } = [.. moves.Select(Move.From)];
        }

        /// <summary>An item the two sides show differently, with the reason and the line of each side; none where the item is not shown.</summary>
        private sealed record Difference(string Reason, Item Item, string? InAzureDevOps, string? InCards);
    }
}
