using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using UnitPorts = Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence.UnitReaderTest.UnitPorts;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// What Organisation set-up and the demo data write about Teams and Portfolios: a unit added, a unit removed
    /// by its level, a save that keeps a stale edit out, over the rows of a real database. The store is taken
    /// from the container by its public contract.
    /// </summary>
    [TestFixture]
    public class UnitStoreTest
    {
        private const int SharedNumber = 7;

        private static readonly string[] CheckoutRevampOnly = ["Checkout Revamp"];

        private static readonly string[] PaymentsCrewOnly = ["Payments Crew"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = UnitPorts.NewHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task A_team_that_is_added_and_saved_is_stored_with_its_name_and_connection()
        {
            var connection = await UnitPorts.AConnection(harness);

            using (var scope = harness.NewScope())
            {
                var store = UnitPorts.Store(scope);
                await store.Ask("Add", UnitPorts.ATeam(0, "Payments Crew", connection));
                await store.Ask("SaveChanges");
            }

            var stored = await ReadStored(context => context.Teams.AsNoTracking().Select(team => $"{team.Name} on {team.WorkTrackingSystemConnectionId}").ToListAsync());

            Assert.That(stored, Is.EqualTo(new[] { $"Payments Crew on {connection}" }), "WHAT: the saved Team is not what was added. WHY: creating a unit stores it once. HOW: add the Team to the Team table and save the scope's changes.");
        }

        [Test]
        public async Task A_portfolio_that_is_added_and_saved_is_stored_with_its_name_and_connection()
        {
            var connection = await UnitPorts.AConnection(harness);

            using (var scope = harness.NewScope())
            {
                var store = UnitPorts.Store(scope);
                await store.Ask("Add", UnitPorts.APortfolio(0, "Checkout Revamp", connection));
                await store.Ask("SaveChanges");
            }

            var stored = await ReadStored(context => context.Portfolios.AsNoTracking().Select(portfolio => $"{portfolio.Name} on {portfolio.WorkTrackingSystemConnectionId}").ToListAsync());

            Assert.That(stored, Is.EqualTo(new[] { $"Checkout Revamp on {connection}" }), "WHAT: the saved Portfolio is not what was added. WHY: creating a unit stores it once. HOW: add the Portfolio to the Portfolio table and save the scope's changes.");
        }

        [Test]
        public async Task A_team_that_is_added_stays_unstored_until_the_changes_are_saved()
        {
            var connection = await UnitPorts.AConnection(harness);

            using (var scope = harness.NewScope())
            {
                await UnitPorts.Store(scope).Ask("Add", UnitPorts.ATeam(0, "Payments Crew", connection));
            }

            var stored = await ReadStored(context => context.Teams.AsNoTracking().CountAsync());

            Assert.That(stored, Is.Zero, "WHAT: a Team was stored by Add alone. WHY: callers add several units and save once, and a failed step must leave nothing behind. HOW: keep Add in the scope's changes until SaveChanges.");
        }

        [Test]
        public async Task Removing_a_team_removes_its_work_on_features_and_leaves_the_portfolio_that_shares_its_number()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                var team = UnitPorts.ATeam(SharedNumber, "Payments Crew", connection);
                context.Teams.Add(team);
                context.Portfolios.Add(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection));
                context.Features.Add(new Feature(team, 3) { Name = "Mobile checkout", ReferenceId = "F-1", Order = "1" });
            });

            using (var scope = harness.NewScope())
            {
                var store = UnitPorts.Store(scope);
                await store.Ask("Remove", UnitId.ForTeam(SharedNumber));
                await store.Ask("SaveChanges");
            }

            var left = await ReadStored(async context => (
                Teams: await context.Teams.AsNoTracking().CountAsync(),
                Portfolios: await context.Portfolios.AsNoTracking().Select(portfolio => portfolio.Name).ToListAsync(),
                WorkOnFeatures: await context.Set<FeatureWork>().AsNoTracking().CountAsync(),
                Features: await context.Features.AsNoTracking().CountAsync()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(left.Teams, Is.Zero, "WHAT: the Team is still stored. WHY: removing a unit deletes it. HOW: remove the Team by its number from the Team table.");
                Assert.That(left.WorkOnFeatures, Is.Zero, "WHAT: the Team's work on Features is still stored. WHY: it belongs to the Team and would point at nobody. HOW: remove the Team's work on Features with it.");
                Assert.That(left.Portfolios, Is.EqualTo(CheckoutRevampOnly), "WHAT: the Portfolio with the Team's number was changed. WHY: units are numbered per level. HOW: remove from the Team table only.");
                Assert.That(left.Features, Is.EqualTo(1), "WHAT: the Feature the Team worked on was removed. WHY: it belongs to its Portfolio. HOW: remove only the Team's own work.");
            }
        }

        [Test]
        public async Task Removing_a_portfolio_leaves_the_team_that_shares_its_number()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.Add(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection));
            });

            using (var scope = harness.NewScope())
            {
                var store = UnitPorts.Store(scope);
                await store.Ask("Remove", UnitId.ForPortfolio(SharedNumber));
                await store.Ask("SaveChanges");
            }

            var left = await ReadStored(async context => (
                Portfolios: await context.Portfolios.AsNoTracking().CountAsync(),
                Teams: await context.Teams.AsNoTracking().Select(team => team.Name).ToListAsync()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(left.Portfolios, Is.Zero, "WHAT: the Portfolio is still stored. WHY: removing a unit deletes it. HOW: remove the Portfolio by its number from the Portfolio table.");
                Assert.That(left.Teams, Is.EqualTo(PaymentsCrewOnly), "WHAT: the Team with the Portfolio's number was changed. WHY: units are numbered per level. HOW: remove from the Portfolio table only.");
            }
        }

        [Test]
        public async Task An_edit_with_a_stale_token_is_refused_and_leaves_the_stored_team_as_it_was()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context => context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection)));

            using (var scope = harness.NewScope())
            {
                var team = (Team)(await UnitPorts.Reader(scope).Ask("FindTeam", SharedNumber))!;
                team.Name = "Renamed Crew";
                var store = UnitPorts.Store(scope);
                await store.Ask("ApplyConcurrencyTokenForEdit", team, Guid.NewGuid());

                await Assert.ThatAsync(() => store.Ask("SaveChanges"), Throws.TypeOf<DbUpdateConcurrencyException>(), "WHAT: an edit made against a token that is no longer the stored one was saved. WHY: two people editing one Team must not overwrite each other silently. HOW: make the stored token the condition of the update.");
            }

            var name = await ReadStored(context => context.Teams.AsNoTracking().Select(team => team.Name).SingleAsync());

            Assert.That(name, Is.EqualTo("Payments Crew"), "WHAT: the stored Team changed although its edit was refused. WHY: a refused edit leaves the stored row alone. HOW: do not write the row.");
        }

        [Test]
        public async Task An_edit_with_the_current_token_is_saved_and_advances_the_token()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context => context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection)));
            var before = await ReadStored(context => context.Teams.AsNoTracking().Select(team => team.ConcurrencyToken).SingleAsync());

            using (var scope = harness.NewScope())
            {
                var team = (Team)(await UnitPorts.Reader(scope).Ask("FindTeam", SharedNumber))!;
                team.Name = "Renamed Crew";
                var store = UnitPorts.Store(scope);
                await store.Ask("ApplyConcurrencyTokenForEdit", team, before);
                await store.Ask("SaveChanges");
            }

            var after = await ReadStored(context => context.Teams.AsNoTracking().Select(team => $"{team.Name}|{team.ConcurrencyToken != before}").SingleAsync());

            Assert.That(after, Is.EqualTo("Renamed Crew|True"), "WHAT: an edit with the current token was not saved with a new token. WHY: the next editor must see the token move on. HOW: give the entity a new token and compare the old one on save.");
        }

        private async Task<T> ReadStored<T>(Func<LighthouseAppContext, Task<T>> read)
        {
            using var scope = harness.NewScope();

            return await read(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }
    }
}
