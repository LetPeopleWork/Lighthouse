using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// The terminology rows as the named store hands them out, over a database of the test's own: a key no row
    /// holds gives nothing, a row found by key and changed is written by the next save, and an empty table gives
    /// an empty list.
    /// </summary>
    [TestFixture]
    public class TerminologyStoreTest
    {
        private const string StoreContract = "Lighthouse.Backend.Modules.OrganisationSetup.Application.ITerminologyStore";

        private const string StoreAdapter = "Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence.TerminologyStore";

        private static readonly string[] RowsAfterTheSave = ["team=Squad", "teams="];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public void A_key_no_row_holds_gives_nothing()
        {
            GivenRows(Row(1, "team", "Team"), Row(2, "teams", "Teams"));

            using var scope = harness.NewScope();
            var found = StoreUnderTest.In(scope).FindByKey("nobody");

            Assert.That(found, Is.Null, "A lookup for a key that no row holds did not answer with nothing. The service would treat an invented row as a word. Return null for an absent key.");
        }

        [Test]
        public void A_value_changed_on_the_row_found_by_key_is_read_back_by_the_next_reader_and_leaves_the_other_row_alone()
        {
            GivenRows(Row(1, "team", "Team"), Row(2, "teams", "Teams"));

            using (var scope = harness.NewScope())
            {
                var store = StoreUnderTest.In(scope);
                store.FindByKey("team")!.Value = "Squad";
                store.Save();
            }

            Assert.That(
                StoredValues(),
                Is.EqualTo(RowsAfterTheSave),
                "A second reader did not see exactly the saved change. The row found by key must be tracked so that Save writes its new value, and the row nobody changed must stay as it was.");
        }

        [Test]
        public void An_empty_table_gives_an_empty_list()
        {
            GivenRows();

            using var scope = harness.NewScope();
            var all = StoreUnderTest.In(scope).AllById();

            Assert.That(all, Is.Empty, "An empty terminology table answered with rows. Answer an empty list, so a caller that seeds the level words sees that none are stored.");
        }

        private static TerminologyEntry Row(int id, string key, string defaultValue)
            => new() { Id = id, Key = key, Description = $"The word {key}", DefaultValue = defaultValue, Value = string.Empty };

        private void GivenRows(params TerminologyEntry[] rows)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.TerminologyEntries.RemoveRange(context.TerminologyEntries);
            context.TerminologyEntries.AddRange(rows);
            context.SaveChanges();
        }

        private string[] StoredValues()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            return [.. context.TerminologyEntries.AsNoTracking().OrderBy(row => row.Id).Select(row => $"{row.Key}={row.Value}")];
        }

        /// <summary>The terminology store as the production assembly declares it, called by member name so that a missing store fails an assertion.</summary>
        internal sealed class StoreUnderTest(object adapter)
        {
            public static StoreUnderTest In(IServiceScope scope)
            {
                var production = typeof(Team).Assembly;
                var contract = production.GetType(StoreContract);
                var type = production.GetType(StoreAdapter);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(contract, Is.Not.Null, $"The port {StoreContract} does not exist yet. Terminology rows must be read and written through a named store; create the contract with the members the callers use: AllById, FindByKey and Save.");
                    Assert.That(type, Is.Not.Null, $"The adapter {StoreAdapter} does not exist yet. Create the plain adapter over the database context that implements the port.");
                }

                Assert.That(contract!.IsAssignableFrom(type), Is.True, $"{StoreAdapter} does not implement {StoreContract}.");

                return new StoreUnderTest(ActivatorUtilities.CreateInstance(scope.ServiceProvider, type!));
            }

            public TerminologyEntry? FindByKey(string key) => (TerminologyEntry?)Call("FindByKey", key);

            public IReadOnlyList<TerminologyEntry> AllById() => (IReadOnlyList<TerminologyEntry>)Call("AllById")!;

            public void Save() => Call("Save");

            private object? Call(string member, params object[] arguments)
            {
                var method = adapter.GetType().GetMethod(member, BindingFlags.Public | BindingFlags.Instance, arguments.Select(argument => argument.GetType()).ToArray());

                Assert.That(method, Is.Not.Null, $"The store {adapter.GetType().Name} has no public member {member} taking {arguments.Length} argument(s). Give the named port the members the callers use.");

                var result = method!.Invoke(adapter, arguments);
                if (result is not Task task)
                {
                    return result;
                }

                task.GetAwaiter().GetResult();

                return null;
            }
        }
    }
}
