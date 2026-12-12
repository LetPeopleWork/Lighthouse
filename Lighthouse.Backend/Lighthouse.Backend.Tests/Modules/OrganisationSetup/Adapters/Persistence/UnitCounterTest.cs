using System.Data;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// The one counter numbers every new unit: each number is taken once, in order, and is written the moment it is
    /// taken, so no later writer can take it again.
    /// </summary>
    [TestFixture]
    public class UnitCounterTest
    {
        private static readonly int[] TheFirstThreeNumbers = [1, 2, 3];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private LighthouseAppContext ContextOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

        private int TheStoredNext()
        {
            using var scope = harness.NewScope();
            return ContextOf(scope).Set<UnitCounter>().AsNoTracking().Single().Next;
        }

        [Test]
        public async Task Two_numbers_taken_in_a_row_follow_each_other_and_the_counter_is_moved_on_before_any_save()
        {
            using var scope = harness.NewScope();
            var context = ContextOf(scope);

            var first = await UnitCounter.TakeNext(context, CancellationToken.None);
            var second = await UnitCounter.TakeNext(context, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(second, Is.EqualTo(first + 1));
                Assert.That(TheStoredNext(), Is.EqualTo(second + 1),
                    "A number is written when it is taken, so a second writer cannot take it while the first has not saved.");
            }
        }

        [Test]
        public async Task Taking_a_number_leaves_a_connection_it_opened_closed()
        {
            using var scope = harness.NewScope();
            var context = ContextOf(scope);

            await UnitCounter.TakeNext(context, CancellationToken.None);

            Assert.That(context.Database.GetDbConnection().State, Is.EqualTo(ConnectionState.Closed));
        }

        [Test]
        public async Task Taking_a_number_leaves_a_connection_the_caller_opened_open()
        {
            using var scope = harness.NewScope();
            var context = ContextOf(scope);
            await context.Database.OpenConnectionAsync();

            await UnitCounter.TakeNext(context, CancellationToken.None);

            Assert.That(context.Database.GetDbConnection().State, Is.EqualTo(ConnectionState.Open));
        }

        [Test]
        public async Task A_database_without_the_counter_row_refuses_to_number_a_unit_and_says_how_to_recover()
        {
            using var scope = harness.NewScope();
            var context = ContextOf(scope);
            await context.Database.ExecuteSqlRawAsync("""DELETE FROM "UnitCounter" """);

            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => UnitCounter.TakeNext(context, CancellationToken.None));

            Assert.That(refusal!.Message, Does.Contain("restore the database from the backup"));
        }

        [Test]
        public async Task A_database_without_SQL_numbers_units_in_order_and_keeps_counting_after_a_save()
        {
            var options = new DbContextOptionsBuilder<CounterOnly>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            int first;
            int second;
            await using (var context = new CounterOnly(options))
            {
                first = await UnitCounter.TakeNext(context, CancellationToken.None);
                second = await UnitCounter.TakeNext(context, CancellationToken.None);
                await context.SaveChangesAsync();
            }

            await using var later = new CounterOnly(options);
            var third = await UnitCounter.TakeNext(later, CancellationToken.None);

            Assert.That(new[] { first, second, third }, Is.EqualTo(TheFirstThreeNumbers));
        }

        private sealed class CounterOnly(DbContextOptions<CounterOnly> options) : DbContext(options)
        {
            protected override void OnModelCreating(ModelBuilder modelBuilder)
                => modelBuilder.Entity<UnitCounter>().ToTable(UnitCounter.TableName);
        }
    }
}
