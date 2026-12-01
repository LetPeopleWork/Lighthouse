using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>A type line dismissed once for every admin, over a database of the test's own.</summary>
    [TestFixture]
    public class UpgradeNoteDismissalStoreTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private async Task<bool> DismissInAScope(int connectionId, string type)
        {
            using var scope = harness.NewScope();
            return await new UpgradeNoteDismissalStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), TestToday.Clock)
                .Dismiss(connectionId, type, CancellationToken.None);
        }

        private async Task<IReadOnlyList<(int ConnectionId, string Type)>> AllDismissed()
        {
            using var scope = harness.NewScope();
            return await new UpgradeNoteDismissalStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), TestToday.Clock)
                .All(CancellationToken.None);
        }

        // A context of its own over the harness's database, with a step that runs just before its save writes.
        private LighthouseAppContext AContextThatFirst(Func<Task> beforeTheSave)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite($"DataSource={harness.DatabasePath};Pooling=False", DatabaseConfigurator.ConfigureSqlite)
                .AddInterceptors(new BeforeTheSave(beforeTheSave))
                .Options;
            return new LighthouseAppContext(options, new FakeCryptoService(), NullLogger<LighthouseAppContext>.Instance);
        }

        [Test]
        public async Task The_first_dismissal_of_a_pair_is_stored_and_the_same_pair_in_another_case_is_dismissed_already()
        {
            var first = await DismissInAScope(4, "Epic");
            var again = await DismissInAScope(4, "EPIC");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first, Is.True);
                Assert.That(again, Is.False);
                Assert.That(await AllDismissed(), Is.EqualTo(new[] { (4, "Epic") }));
            }
        }

        [Test]
        public async Task When_another_admin_dismisses_the_same_pair_meanwhile_the_dismissal_is_dismissed_already()
        {
            await using var context = AContextThatFirst(() => DismissInAScope(4, "EPIC"));

            var stored = await new UpgradeNoteDismissalStore(context, TestToday.Clock).Dismiss(4, "Epic", CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored, Is.False);
                Assert.That(await AllDismissed(), Is.EqualTo(new[] { (4, "EPIC") }));
            }
        }

        [Test]
        public async Task A_save_that_fails_for_another_cause_is_not_taken_for_a_dismissal()
        {
            await using var context = AContextThatFirst(() => throw new DbUpdateException("The disk is full."));

            await Assert.ThatAsync(() => new UpgradeNoteDismissalStore(context, TestToday.Clock).Dismiss(4, "Epic", CancellationToken.None), Throws.TypeOf<DbUpdateException>());
            Assert.That(await AllDismissed(), Is.Empty);
        }

        private sealed class BeforeTheSave(Func<Task> step) : SaveChangesInterceptor
        {
            public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                await step();
                return result;
            }
        }
    }
}
