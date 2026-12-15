using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// What Organisation set-up and the connection delete read about Teams and Portfolios: the rows of a real
    /// database, a Team and a Portfolio that share a number kept apart, and a connection that two Teams use
    /// answering "in use" instead of failing. The reader is taken from the container by its contract.
    /// </summary>
    [TestFixture]
    public class UnitReaderTest
    {
        private const int SharedNumber = 7;

        private static readonly string[] ThreeTeamsInNumberOrder = ["3 Billing Crew", "7 Payments Crew", "9 Search Crew"];

        private static readonly string[] TwoPortfoliosInNumberOrder = ["2 Platform Move", "7 Checkout Revamp"];

        private static readonly string[] BillingThenSearchCrew = ["Billing Crew", "Search Crew"];

        private static readonly string[] PlatformMoveThenCheckoutRevamp = ["Platform Move", "Checkout Revamp"];

        private static readonly int[] BillingAndSearchCrewNumbers = [3, 9];

        private static readonly int[] PlatformMoveNumber = [5];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = UnitPorts.NewHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task A_team_and_a_portfolio_that_share_a_number_are_found_apart_and_tracked()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.Add(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection));
                context.Features.Add(UnitPorts.AFeature(SharedNumber, "Mobile checkout"));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var team = reader.FindTeam(SharedNumber);
            var portfolio = reader.FindPortfolio(SharedNumber);
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team?.Name, Is.EqualTo("Payments Crew"), $"WHAT: Team {SharedNumber} came back as '{team?.Name}'. WHY: a Team and a Portfolio with the same number are different units. HOW: look a Team up in the Team table only.");
                Assert.That(portfolio?.Name, Is.EqualTo("Checkout Revamp"), $"WHAT: Portfolio {SharedNumber} came back as '{portfolio?.Name}'. WHY: a Team and a Portfolio with the same number are different units. HOW: look a Portfolio up in the Portfolio table only.");
                Assert.That(team is null ? EntityState.Detached : context.Entry(team).State, Is.EqualTo(EntityState.Unchanged), "WHAT: the Team found is not tracked. WHY: callers change it and save it. HOW: return the tracked row the repository returns.");
                Assert.That(portfolio is null ? EntityState.Detached : context.Entry(portfolio).State, Is.EqualTo(EntityState.Unchanged), "WHAT: the Portfolio found is not tracked. WHY: callers change it and save it. HOW: return the tracked row the repository returns.");
            }
        }

        [Test]
        public async Task A_number_that_only_a_team_uses_finds_no_portfolio_and_no_other_team()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context => context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection)));

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var portfolio = reader.FindPortfolio(SharedNumber);
            var otherTeam = reader.FindTeam(404);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolio, Is.Null, $"WHAT: Portfolio {SharedNumber} was found although only a Team has that number. WHY: units are numbered per level. HOW: look a Portfolio up in the Portfolio table.");
                Assert.That(otherTeam, Is.Null, "WHAT: Team 404 was found. WHY: nobody uses that number. HOW: answer nothing for a number without a row.");
            }
        }

        [Test]
        public async Task Every_team_and_every_portfolio_is_listed_by_number_with_its_name()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(UnitPorts.ATeam(9, "Search Crew", connection), UnitPorts.ATeam(3, "Billing Crew", connection), UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.AddRange(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection), UnitPorts.APortfolio(2, "Platform Move", connection));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var teams = reader.AllTeams().Select(team => $"{team.Id} {team.Name}");
            var portfolios = reader.AllPortfolios().Select(portfolio => $"{portfolio.Id} {portfolio.Name}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Is.EqualTo(ThreeTeamsInNumberOrder), "WHAT: the Teams listed differ from the stored three. WHY: directory and checks read every Team once, in number order. HOW: list the Team table and nothing else.");
                Assert.That(portfolios, Is.EqualTo(TwoPortfoliosInNumberOrder), "WHAT: the Portfolios listed differ from the stored two. WHY: directory and checks read every Portfolio once, in number order. HOW: list the Portfolio table and nothing else.");
            }
        }

        [Test]
        public async Task The_names_of_the_asked_teams_are_read_by_number_and_a_number_without_a_team_is_skipped()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(UnitPorts.ATeam(9, "Search Crew", connection), UnitPorts.ATeam(3, "Billing Crew", connection), UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.Add(UnitPorts.APortfolio(2, "Platform Move", connection));
            });

            using var scope = harness.NewScope();
            var names = UnitPorts.Reader(scope).NamesOf([9, 3, 2, 404]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(names.NamesOf([9, 3, 2, 404]), Is.EqualTo(BillingThenSearchCrew), "WHAT: the names read differ from the two stored Teams asked for. WHY: a number without a Team (404, and 2 that only a Portfolio uses) is skipped, never named. HOW: read the asked numbers from the Team table in one query.");
                Assert.That(names.NameOf(SharedNumber), Is.Null, "WHAT: a Team that was not asked for came back named. WHY: only the asked numbers are read. HOW: filter the Team table by the asked numbers.");
            }
        }

        [Test]
        public async Task The_name_and_cutoff_of_every_team_then_every_portfolio_are_listed_in_number_order_keeping_a_shared_number_apart()
        {
            var connection = await UnitPorts.AConnection(harness);
            var searchCrew = UnitPorts.ATeam(9, "Search Crew", connection);
            searchCrew.DoneItemsCutoffDays = 90;
            var paymentsCrew = UnitPorts.ATeam(SharedNumber, "Payments Crew", connection);
            paymentsCrew.DoneItemsCutoffDays = 180;
            var checkoutRevamp = UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection);
            checkoutRevamp.DoneItemsCutoffDays = 365;
            var mobileLaunch = UnitPorts.APortfolio(12, "Mobile Launch", connection);
            mobileLaunch.DoneItemsCutoffDays = 30;
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(searchCrew, paymentsCrew);
                context.Portfolios.AddRange(mobileLaunch, checkoutRevamp);
            });

            using var scope = harness.NewScope();
            var listed = UnitPorts.Reader(scope).AllUnitNamesAndCutoffs();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    listed,
                    Is.EqualTo(new[]
                    {
                        new UnitNameAndCutoff(UnitId.ForTeam(SharedNumber), "Payments Crew", 180),
                        new UnitNameAndCutoff(UnitId.ForTeam(9), "Search Crew", 90),
                        new UnitNameAndCutoff(UnitId.ForPortfolio(SharedNumber), "Checkout Revamp", 365),
                        new UnitNameAndCutoff(UnitId.ForPortfolio(12), "Mobile Launch", 30),
                    }),
                    "WHAT: the units listed with their name and cutoff are not the Teams then the Portfolios, in number order, each with its own cutoff. WHY: the report owner list shows each owner under its level and its own cutoff. HOW: project the Team table, then the Portfolio table, into UnitNameAndCutoff.");
                Assert.That(context.ChangeTracker.Entries(), Is.Empty, "WHAT: listing the names and cutoffs loaded unit rows into the context. WHY: the list is read as a few columns, not as whole units. HOW: project the columns in the query instead of loading the entities.");
            }
        }

        [Test]
        public async Task The_units_stored_on_a_connection_are_only_that_connections_and_come_untracked()
        {
            var connection = await UnitPorts.AConnection(harness, "Story Points");
            var other = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(UnitPorts.ATeam(3, "Billing Crew", connection), UnitPorts.ATeam(SharedNumber, "Payments Crew", other), UnitPorts.ATeam(9, "Search Crew", connection));
                context.Portfolios.AddRange(UnitPorts.APortfolio(5, "Platform Move", connection), UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", other));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var teams = reader.TeamsStoredOnConnection(connection).ToList();
            var portfolios = reader.PortfoliosStoredOnConnection(connection).ToList();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams.Select(team => team.Id), Is.EquivalentTo(BillingAndSearchCrewNumbers), "WHAT: the Teams stored on the connection are not exactly Billing Crew and Search Crew. WHY: the connection check compares what is stored on this connection only. HOW: filter by the connection's number.");
                Assert.That(portfolios.Select(portfolio => portfolio.Id), Is.EquivalentTo(PlatformMoveNumber), "WHAT: the Portfolios stored on the connection are not exactly Platform Move. WHY: the connection check compares what is stored on this connection only. HOW: filter by the connection's number.");
                Assert.That(teams.Select(team => context.Entry(team).State), Is.All.EqualTo(EntityState.Detached), "WHAT: a Team came back tracked. WHY: the check reads the stored copy and must not save it by accident. HOW: read without tracking.");
            }
        }

        [TestCase(0, 0, false, TestName = "A_connection_no_unit_uses_is_not_in_use")]
        [TestCase(1, 0, true, TestName = "A_connection_one_team_uses_is_in_use")]
        [TestCase(2, 0, true, TestName = "A_connection_two_teams_use_is_in_use")]
        [TestCase(0, 1, true, TestName = "A_connection_one_portfolio_uses_is_in_use")]
        [TestCase(0, 2, true, TestName = "A_connection_two_portfolios_use_is_in_use")]
        public async Task A_connection_is_in_use_when_any_team_or_portfolio_stores_it(int teams, int portfolios, bool expected)
        {
            var asked = await UnitPorts.AConnection(harness);
            await UnitPorts.AUnitsStoredOn(harness, asked, teams, portfolios);

            using var scope = harness.NewScope();
            var inUse = UnitPorts.Reader(scope).AnyOnConnection(asked);

            Assert.That(inUse, Is.EqualTo(expected), $"WHAT: a connection stored by {teams} Teams and {portfolios} Portfolios answered in use = {inUse}. WHY: the delete check must say yes for one or more units and no for none, and another connection's units are not this one's. HOW: answer with an existence query on this connection.");
        }

        [TestCase(1,SharedNumber, true, TestName = "A_team_number_is_found_on_the_team_level")]
        [TestCase(2,SharedNumber, false, TestName = "A_team_number_is_not_a_portfolio_on_the_portfolio_level")]
        [TestCase(2,8, true, TestName = "A_portfolio_number_is_found_on_the_portfolio_level")]
        [TestCase(1,8, false, TestName = "A_portfolio_number_is_not_a_team_on_the_team_level")]
        public async Task A_unit_exists_only_on_the_level_it_is_stored_on(int level, int number, bool expected)
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.Add(UnitPorts.APortfolio(8, "Checkout Revamp", connection));
                context.Features.AddRange(UnitPorts.AFeature(SharedNumber, "Mobile checkout"), UnitPorts.AFeature(8, "Saved baskets"));
            });

            using var scope = harness.NewScope();
            var exists = UnitPorts.Reader(scope).Exists(new UnitId(new LevelId(level), number));

            Assert.That(exists, Is.EqualTo(expected), $"WHAT: the {level} unit {number} answered exists = {exists}. WHY: a Team, a Portfolio and a Feature may share a number, so the level decides the table. HOW: look the unit up on its own level only.");
        }

        [Test]
        public void No_team_and_no_portfolio_is_counted_when_nothing_is_stored()
        {
            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reader.TeamCount(), Is.Zero, "WHAT: Teams were counted in an empty database. WHY: the free-tier limit counts stored Teams only. HOW: count the rows of the Team table.");
                Assert.That(reader.PortfolioCount(), Is.Zero, "WHAT: Portfolios were counted in an empty database. WHY: the free-tier limit counts stored Portfolios only. HOW: count the rows of the Portfolio table.");
            }
        }

        [Test]
        public async Task Every_stored_team_is_counted_whatever_its_connection_and_a_portfolio_is_never_counted_as_a_team()
        {
            var connection = await UnitPorts.AConnection(harness);
            var otherConnection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(UnitPorts.ATeam(3, "Billing Crew", connection));
                context.Teams.Add(UnitPorts.ATeam(9, "Search Crew", otherConnection));
                context.Portfolios.Add(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reader.TeamCount(), Is.EqualTo(2), "WHAT: the two stored Teams, each on its own connection, were not counted as 2. WHY: the free-tier limit counts every stored Team, whatever its connection, and never a Portfolio. HOW: count the rows of the Team table, not the Teams per connection.");
                Assert.That(reader.PortfolioCount(), Is.EqualTo(1), "WHAT: the one stored Portfolio was not counted as 1. WHY: the free-tier limit counts stored Portfolios only, never a Team. HOW: count the rows of the Portfolio table.");
            }
        }

        [Test]
        public async Task Each_connection_counts_its_own_teams_and_its_own_portfolios()
        {
            var connection = await UnitPorts.AConnection(harness);
            var otherConnection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(UnitPorts.ATeam(3, "Billing Crew", connection), UnitPorts.ATeam(9, "Search Crew", connection), UnitPorts.ATeam(SharedNumber, "Payments Crew", otherConnection));
                context.Portfolios.Add(UnitPorts.APortfolio(5, "Platform Move", otherConnection));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var teams = reader.TeamCountsByConnection();
            var portfolios = reader.PortfolioCountsByConnection();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Is.EquivalentTo(new Dictionary<int, int> { [connection] = 2, [otherConnection] = 1 }), "WHAT: the Teams per connection are not 2 on the first and 1 on the other. WHY: the connection list shows how many Teams read from each connection. HOW: group every stored Team by its connection.");
                Assert.That(portfolios, Is.EquivalentTo(new Dictionary<int, int> { [otherConnection] = 1 }), "WHAT: the Portfolios per connection are not 1 on the other connection alone. WHY: a connection no Portfolio reads from has no count, and a Team is never counted as a Portfolio. HOW: group every stored Portfolio by its connection.");
            }
        }

        [Test]
        public async Task The_units_owning_fields_on_a_connection_are_listed_by_number()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(UnitPorts.ATeam(9, "Search Crew", connection), UnitPorts.ATeam(3, "Billing Crew", connection));
                context.Portfolios.AddRange(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection), UnitPorts.APortfolio(2, "Platform Move", connection));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var teams = reader.TeamOwnershipOnConnection(connection).Select(owner => owner.Name);
            var portfolios = reader.PortfolioOwnershipOnConnection(connection).Select(owner => owner.Name);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Is.EqualTo(BillingThenSearchCrew), "WHAT: the Teams owning fields on the connection are not Billing Crew then Search Crew. WHY: the connection check names the owners in a stable order, by number. HOW: order the Teams of the connection by number.");
                Assert.That(portfolios, Is.EqualTo(PlatformMoveThenCheckoutRevamp), "WHAT: the Portfolios owning fields on the connection are not Platform Move then Checkout Revamp. WHY: the connection check names the owners in a stable order, by number. HOW: order the Portfolios of the connection by number.");
            }
        }

        [TestCase(2, 0, TestName = "Deleting_a_connection_that_two_teams_use_answers_conflict")]
        [TestCase(0, 2, TestName = "Deleting_a_connection_that_two_portfolios_use_answers_conflict")]
        [TestCase(1, 0, TestName = "Deleting_a_connection_that_one_team_uses_answers_conflict")]
        public async Task Deleting_a_connection_that_units_use_is_refused_with_a_conflict(int teams, int portfolios)
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.AUnitsStoredOn(harness, connection, teams, portfolios);

            using var scope = harness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionController>(scope.ServiceProvider);
            var answer = await Answer(() => controller.DeleteWorkTrackingSystemConnectionAsync(connection));

            Assert.That(answer, Is.InstanceOf<ConflictObjectResult>(), $"WHAT: deleting a connection that {teams} Teams and {portfolios} Portfolios use did not answer 409 conflict: {answer}. WHY: the documented answer is that a connection in use cannot be deleted, never a server error. HOW: ask the unit reader whether any unit uses the connection.");
        }

        private static async Task<object> Answer(Func<Task<ActionResult>> delete)
        {
            try
            {
                return await delete();
            }
            catch (InvalidOperationException failure)
            {
                return $"the delete failed with {failure.GetType().Name}: {failure.Message}";
            }
        }
    }
}
