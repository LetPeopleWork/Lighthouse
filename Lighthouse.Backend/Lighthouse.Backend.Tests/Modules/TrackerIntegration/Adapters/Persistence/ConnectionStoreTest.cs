using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Persistence
{
    /// <summary>
    /// What a caller that also writes a work tracking connection changes, over the rows of a real database: a changed
    /// option stored once the changes are saved, a removal of an id nobody holds that touches nothing, and the same
    /// rows left after any seeded set is updated and removed. The store is taken from the container by its contract.
    /// </summary>
    [TestFixture]
    public class ConnectionStoreTest
    {
        private const string Renamed = " renamed";

        private const string Changed = "!";

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = UnitPorts.NewHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task A_changed_option_is_stored_when_the_changes_are_saved()
        {
            var ids = await UnitPorts.ConnectionSets.Stored(harness, [new UnitPorts.ConnectionSpec("Payments Jira", WorkTrackingSystems.Jira, [new UnitPorts.OptionSpec("url", "https://payments.example", false)], [], 0)]);

            using (var scope = harness.NewScope())
            {
                var connection = UnitPorts.FindConnection(scope, ids[0])!;
                connection.Options.Single().Value = "https://payments.changed.example";
                UnitPorts.UpdateConnection(scope, connection);
                await UnitPorts.SaveConnectionChanges(scope);
            }

            var stored = await ReadStored(context => context.WorkTrackingSystemConnections.AsNoTracking().Include(connection => connection.Options).SingleAsync());

            Assert.That(stored.Options.Single().Value, Is.EqualTo("https://payments.changed.example"), "WHAT: the changed option was not stored by the save. WHY: an admin who edits a connection expects the edit to stay. HOW: save the scope's changes when the store saves.");
        }

        [Test]
        public async Task A_new_connection_is_stored_with_an_id_and_its_secret_encrypted_when_the_changes_are_saved()
        {
            using var sealing = UnitPorts.NewHarness(services => services.AddSingleton<ICryptoService, SealingCryptoService>());
            var connection = new WorkTrackingSystemConnection
            {
                Name = "Payments Jira",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
            };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "url", Value = "https://payments.example", IsSecret = false });
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "apiToken", Value = "s3cret-token", IsSecret = true });

            using (var scope = sealing.NewScope())
            {
                UnitPorts.AddConnection(scope, connection);
                await UnitPorts.SaveConnectionChanges(scope);
            }

            var stored = await ReadStoredFrom(sealing, context => context.WorkTrackingSystemConnections.AsNoTracking().Include(row => row.Options).SingleAsync());
            var options = stored.Options.ToDictionary(option => option.Key, option => option.Value);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.Id, Is.GreaterThan(0), "WHAT: the added connection got no generated id. WHY: callers address a connection by its id once it is saved. HOW: add the connection to the scope's context so the save inserts it.");
                Assert.That(stored.Name, Is.EqualTo("Payments Jira"), "WHAT: the added connection was stored under another name. WHY: the admin named it. HOW: store the connection as handed in.");
                Assert.That(options["url"], Is.EqualTo("https://payments.example"), "WHAT: a plain option was changed on its way to the database. WHY: only secrets are encrypted. HOW: leave non-secret values as typed.");
                Assert.That(options["apiToken"], Is.EqualTo(SealingCryptoService.Seal("s3cret-token")), "WHAT: the secret option was not stored encrypted. WHY: a stored secret in plain text leaks with the database. HOW: add the connection through the context's save so secrets are encrypted on save.");
            }
        }

        [Test]
        public async Task Removing_an_id_nobody_holds_leaves_every_stored_connection_as_it_was()
        {
            var set = new[]
            {
                new UnitPorts.ConnectionSpec("Payments Jira", WorkTrackingSystems.Jira, [new UnitPorts.OptionSpec("url", "https://payments.example", false)], [], 0),
                new UnitPorts.ConnectionSpec("Billing Jira", WorkTrackingSystems.Jira, [new UnitPorts.OptionSpec("url", "https://billing.example", false)], [], 0),
            };
            var ids = await UnitPorts.ConnectionSets.Stored(harness, set);

            using (var scope = harness.NewScope())
            {
                UnitPorts.RemoveConnection(scope, ids.Max() + 1000);
                await UnitPorts.SaveConnectionChanges(scope);
            }

            var left = await ReadAllStored();

            Assert.That(left, Is.EqualTo(set.Select(UnitPorts.ConnectionSets.Described)), "WHAT: removing an id nobody holds changed the stored connections. WHY: a remove for a connection that is already gone must be harmless. HOW: remove nothing when no row has the id.");
        }

        /// <summary>L1: over any seeded set, updating some connections and removing others, then saving, leaves exactly the rows built from the seed.</summary>
        [Test]
        public async Task Updating_some_and_removing_the_others_of_any_stored_set_leaves_the_rows_built_from_the_seed()
        {
            var failure = await UnitPorts.ConnectionSets.FirstFailure(LeavesWhatTheSeedPredicts);

            Assert.That(failure, Is.Null, $"WHAT: the store left rows other than the seed predicts; first failure: {failure}. WHY: every writer leaves the same rows as before. HOW: update, remove and save through the same calls on the same context.");
        }

        private static async Task<string?> LeavesWhatTheSeedPredicts(IReadOnlyList<UnitPorts.ConnectionSpec> set)
        {
            using var harness = UnitPorts.NewHarness();
            var ids = await UnitPorts.ConnectionSets.Stored(harness, set);

            using (var scope = harness.NewScope())
            {
                foreach (var (index, id) in ids.Index())
                {
                    if (index % 2 == 0)
                    {
                        UnitPorts.RemoveConnection(scope, id);
                        continue;
                    }

                    var connection = UnitPorts.FindConnection(scope, id)!;
                    connection.Name += Renamed;
                    var firstOption = connection.Options.OrderBy(option => option.Key).FirstOrDefault();
                    if (firstOption is not null)
                    {
                        firstOption.Value += Changed;
                    }

                    UnitPorts.UpdateConnection(scope, connection);
                }

                await UnitPorts.SaveConnectionChanges(scope);
            }

            var expected = set.Index().Where(entry => entry.Index % 2 == 1).Select(entry => UnitPorts.ConnectionSets.Described(UpdatedLikeTheTest(entry.Item))).ToList();
            var left = await ReadAllStored(harness);

            return left.SequenceEqual(expected) ? null : $"expected [{string.Join("; ", expected)}] but stored [{string.Join("; ", left)}]";
        }

        private static UnitPorts.ConnectionSpec UpdatedLikeTheTest(UnitPorts.ConnectionSpec spec)
        {
            var first = spec.Options.OrderBy(option => option.Key).FirstOrDefault();

            return spec with
            {
                Name = spec.Name + Renamed,
                Options = [.. spec.Options.Select(option => option == first ? option with { Value = option.Value + Changed } : option)],
            };
        }

        private static async Task<List<string>> ReadAllStored(ServicePortHarness from)
        {
            using var scope = from.NewScope();
            var stored = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(connection => connection.Options)
                .Include(connection => connection.AdditionalFieldDefinitions)
                .Include(connection => connection.WriteBackMappingDefinitions)
                .OrderBy(connection => connection.Id)
                .ToListAsync();

            return [.. stored.Select(UnitPorts.ConnectionSets.Described)];
        }

        private Task<List<string>> ReadAllStored() => ReadAllStored(harness);

        private Task<T> ReadStored<T>(Func<LighthouseAppContext, Task<T>> read) => ReadStoredFrom(harness, read);

        private static async Task<T> ReadStoredFrom<T>(ServicePortHarness from, Func<LighthouseAppContext, Task<T>> read)
        {
            using var scope = from.NewScope();

            return await read(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        /// <summary>A crypto service whose stored form differs from the typed one, so a test can tell encrypted from plain.</summary>
        private sealed class SealingCryptoService : ICryptoService
        {
            private const string Marker = "sealed:";

            public static string Seal(string plainText) => Marker + plainText;

            public string Encrypt(string plainText) => Seal(plainText);

            public string Encrypt(string plainText, EncryptionKey key) => Seal(plainText);

            public string Decrypt(string cipherText) => cipherText[Marker.Length..];

            public SecretReadResult Read(string storedValue)
                => storedValue.StartsWith(Marker, StringComparison.Ordinal)
                    ? new SecretReadResult(SecretState.Envelope, storedValue[Marker.Length..], null)
                    : new SecretReadResult(SecretState.LegacyPlaintext, storedValue, null);
        }
    }
}
