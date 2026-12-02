using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Persistence
{
    /// <summary>
    /// What a caller that only reads a work tracking connection is told, over the rows of a real database: a connection
    /// comes with its options, additional fields and write-back mappings and is tracked by the scope, and an id nobody
    /// holds finds nothing. The reader is taken from the container by its contract.
    /// </summary>
    [TestFixture]
    public class ConnectionReaderTest
    {
        private static readonly string[] TheTwoFields = ["Story Points", "Epic Link"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = UnitPorts.NewHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task A_connection_is_found_with_its_options_additional_fields_and_write_back_mappings_and_is_tracked()
        {
            var connection = new UnitPorts.ConnectionSpec(
                "Payments Jira",
                WorkTrackingSystems.Jira,
                [new UnitPorts.OptionSpec("url", "https://payments.example", false), new UnitPorts.OptionSpec("apiToken", "t0ken", true)],
                TheTwoFields,
                2);
            var other = new UnitPorts.ConnectionSpec("Billing Jira", WorkTrackingSystems.Jira, [new UnitPorts.OptionSpec("url", "https://billing.example", false)], [], 0);
            var ids = await UnitPorts.ConnectionSets.Stored(harness, [connection, other]);

            using var scope = harness.NewScope();
            var found = UnitPorts.FindConnection(scope, ids[0]);
            var tracked = found is not null && scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Entry(found).State != EntityState.Detached;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(found, Is.Not.Null, "WHAT: a stored connection was not found by its id. WHY: every caller that opens a connection starts here. HOW: read the connection with this id.");
                Assert.That(
                    found is null ? null : UnitPorts.ConnectionSets.Described(found),
                    Is.EqualTo(UnitPorts.ConnectionSets.Described(connection)),
                    "WHAT: the connection came back without all it was stored with. WHY: callers read its options, its additional fields and its write-back mappings from this one answer. HOW: load the options, the additional fields and the write-back mappings with the connection.");
                Assert.That(tracked, Is.True, "WHAT: the connection is not tracked by the scope's context. WHY: a saved secret is encrypted and a stale token refused only for entries the context tracks. HOW: read the connection tracked.");
            }
        }

        [Test]
        public async Task An_id_nobody_holds_finds_nothing_and_does_not_exist_while_a_stored_id_exists()
        {
            var ids = await UnitPorts.ConnectionSets.Stored(harness, [new UnitPorts.ConnectionSpec("Payments Jira", WorkTrackingSystems.Jira, [], [], 0)]);
            var absent = ids[0] + 1000;

            using var scope = harness.NewScope();
            var answers = (
                Found: UnitPorts.FindConnection(scope, absent),
                AbsentExists: UnitPorts.ConnectionExists(scope, absent),
                StoredExists: UnitPorts.ConnectionExists(scope, ids[0]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answers.Found, Is.Null, "WHAT: a connection was found for an id nobody holds. WHY: callers treat a missing connection as not found. HOW: answer nothing for an absent id.");
                Assert.That(answers.AbsentExists, Is.False, "WHAT: an id nobody holds was said to exist. WHY: callers answer not found when it does not. HOW: ask whether a row with this id is stored.");
                Assert.That(answers.StoredExists, Is.True, "WHAT: a stored id was said not to exist. WHY: callers act on a connection only when it exists. HOW: ask whether a row with this id is stored.");
            }
        }

        /// <summary>L1: over any seeded set, finding and asking after a connection answers what was stored, tracked, with its three includes.</summary>
        [Test]
        public async Task Finding_and_asking_after_any_stored_connection_answers_what_was_stored_over_seeded_sets()
        {
            var failure = await UnitPorts.ConnectionSets.FirstFailure(AnswersMatchWhatWasStored);

            Assert.That(failure, Is.Null, $"WHAT: the reader answered something other than what was stored; first failure: {failure}. WHY: every caller gets the rows, options, fields and mappings it had before, tracked. HOW: delegate to the same read with the same includes, tracked.");
        }

        [Test]
        public async Task All_connections_come_in_stored_order_with_their_includes_tracked_and_a_connection_added_afterwards_is_not_in_the_list()
        {
            var first = new UnitPorts.ConnectionSpec(
                "Payments Jira",
                WorkTrackingSystems.Jira,
                [new UnitPorts.OptionSpec("url", "https://payments.example", false), new UnitPorts.OptionSpec("apiToken", "t0ken", true)],
                TheTwoFields,
                2);
            var second = new UnitPorts.ConnectionSpec("Billing Jira", WorkTrackingSystems.Jira, [new UnitPorts.OptionSpec("url", "https://billing.example", false)], [], 0);
            await UnitPorts.ConnectionSets.Stored(harness, [first, second]);

            using var scope = harness.NewScope();
            var listed = UnitPorts.AllConnections(scope);
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var allTracked = listed.All(connection => context.Entry(connection).State != EntityState.Detached);
            var listedBefore = listed.Count;
            await UnitPorts.Stored(harness, other => other.WorkTrackingSystemConnections.Add(new WorkTrackingSystemConnection { Name = "Late Jira", WorkTrackingSystem = WorkTrackingSystems.Jira }));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    listed.Select(UnitPorts.ConnectionSets.Described),
                    Is.EqualTo(new[] { UnitPorts.ConnectionSets.Described(first), UnitPorts.ConnectionSets.Described(second) }),
                    "WHAT: the list of connections lacks a stored connection, holds them in another order or lacks loaded options, additional fields or write-back mappings. WHY: callers iterate every connection and read those from this one answer. HOW: return every connection in the repository's order with the same includes.");
                Assert.That(allTracked, Is.True, "WHAT: a listed connection is not tracked by the scope's context. WHY: a saved secret is encrypted and a stale token refused only for entries the context tracks. HOW: read the list tracked.");
                Assert.That(listed, Has.Count.EqualTo(listedBefore).And.Count.EqualTo(2), "WHAT: the list changed after a connection was added. WHY: callers that walk the list while saving must see a fixed list. HOW: materialise the list before returning it.");
                Assert.That(listed.Select(connection => connection.Name), Does.Not.Contain("Late Jira"), "WHAT: a connection added after the call is in the earlier list. WHY: the list is an answer, not a live query. HOW: materialise the list before returning it.");
            }
        }

        /// <summary>L1: over any seeded set, listing answers every stored connection in stored order, tracked, with its three includes.</summary>
        [Test]
        public async Task Listing_connections_answers_every_stored_connection_in_stored_order_over_seeded_sets()
        {
            var failure = await UnitPorts.ConnectionSets.FirstFailure(ListMatchesWhatWasStored);

            Assert.That(failure, Is.Null, $"WHAT: the reader listed something other than what was stored; first failure: {failure}. WHY: every caller gets the rows, order, options, fields and mappings it had before, tracked. HOW: delegate to the same read with the same includes, tracked, materialised.");
        }

        private static async Task<string?> ListMatchesWhatWasStored(IReadOnlyList<UnitPorts.ConnectionSpec> set)
        {
            using var harness = UnitPorts.NewHarness();
            await UnitPorts.ConnectionSets.Stored(harness, set);

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var listed = UnitPorts.AllConnections(scope);
            var expected = set.Select(UnitPorts.ConnectionSets.Described).ToList();
            var actual = listed.Select(UnitPorts.ConnectionSets.Described).ToList();

            if (!expected.SequenceEqual(actual))
            {
                return $"listed [{string.Join("; ", actual)}] but stored [{string.Join("; ", expected)}]";
            }

            return listed.Any(connection => context.Entry(connection).State == EntityState.Detached) ? "a listed connection was not tracked" : null;
        }

        private static async Task<string?> AnswersMatchWhatWasStored(IReadOnlyList<UnitPorts.ConnectionSpec> set)
        {
            using var harness = UnitPorts.NewHarness();
            var ids = await UnitPorts.ConnectionSets.Stored(harness, set);

            foreach (var (spec, id) in set.Zip(ids))
            {
                using var scope = harness.NewScope();
                var found = UnitPorts.FindConnection(scope, id);

                if (found is null)
                {
                    return $"{spec.Name} was not found";
                }

                if (UnitPorts.ConnectionSets.Described(found) != UnitPorts.ConnectionSets.Described(spec))
                {
                    return $"{spec.Name} came back as {UnitPorts.ConnectionSets.Described(found)} but was stored as {UnitPorts.ConnectionSets.Described(spec)}";
                }

                if (scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Entry(found).State == EntityState.Detached)
                {
                    return $"{spec.Name} was not tracked";
                }

                if (!UnitPorts.ConnectionExists(scope, id))
                {
                    return $"{spec.Name} was said not to exist";
                }
            }

            using var closing = harness.NewScope();
            var absent = ids.Count == 0 ? 1 : ids.Max() + 1;

            return UnitPorts.FindConnection(closing, absent) is not null || UnitPorts.ConnectionExists(closing, absent)
                ? "an id nobody holds was found or said to exist"
                : null;
        }
    }
}
