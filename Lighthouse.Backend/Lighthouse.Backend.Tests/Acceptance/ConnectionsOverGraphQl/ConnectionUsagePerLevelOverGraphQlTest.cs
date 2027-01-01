using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    [TestFixture]
    public sealed class ConnectionUsagePerLevelOverGraphQlTest : ConnectionsAtThePortTest
    {
        private const int Payments = 1;

        private const int Ledger = 2;

        private const int Unused = 3;

        private static readonly string[] ExpectedPerConnection =
        [
            "connection 1: level 1 has 3, level 2 has 2, level 3 has 1",
            "connection 2: level 1 has 1, level 3 has 1",
            "connection 3: none",
        ];

        [Test]
        public async Task Each_connection_answers_how_many_units_use_it_on_each_level_the_lowest_level_first()
        {
            await GivenConnectionsCanBeAsked();
            await GivenConnections(
                AConnection(Payments, "Payments", WorkTrackingSystems.Jira, "jira.cloud"),
                AConnection(Ledger, "Ledger", WorkTrackingSystems.Jira, "jira.cloud"),
                AConnection(Unused, "Unused", WorkTrackingSystems.Jira, "jira.cloud"));

            // The highest level is stored first, so the order of the answer is not the order of storing.
            await GivenAUnitOnTheThirdLevel(Payments, number: 10);
            await GivenUnitsOn(Payments, level: 2, 11, 12);
            await GivenUnitsOn(Payments, level: 1, 1, 2, 3);
            await GivenAUnitOnTheThirdLevel(Ledger, number: 20);
            await GivenUnitsOn(Ledger, level: 1, 4);

            var answer = await WhenAsked(Alex, "query Connections { connections { id usedBy { levels { level unitCount } } } }");

            Assert.That(UnitsPerLevelIn(answer), Is.EqualTo(ExpectedPerConnection));
        }

        private async Task GivenUnitsOn(int connection, int level, params int[] numbers)
        {
            foreach (var number in numbers)
            {
                await GivenAUnitOn(connection, level, number);
            }
        }

        private Task GivenAUnitOnTheThirdLevel(int connection, int number)
            => Seed(context =>
            {
                var unit = new Portfolio { Id = number, Name = $"Banking {number}", WorkTrackingSystemConnectionId = connection };
                unit.PlaceOnUpperLevel(LevelId.FromNumber(3));
                context.Add(unit);
            });

        private static string[] UnitsPerLevelIn(string answer)
        {
            if (JsonNode.Parse(answer)?["data"]?["connections"] is not JsonArray connections)
            {
                return [answer];
            }

            return [.. connections.Select(connection => $"connection {connection!["id"]}: {LevelsOf(connection["usedBy"]!["levels"]!.AsArray())}")];
        }

        private static string LevelsOf(JsonArray levels)
            => levels.Count == 0
                ? "none"
                : string.Join(", ", levels.Select(level => $"level {level!["level"]} has {level["unitCount"]}"));
    }
}
