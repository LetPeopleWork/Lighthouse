using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    /// <summary>
    /// The reads the team and portfolio repositories name for the unit reader, over a database of the test's own:
    /// which units each read returns, in which order, with which related rows loaded and whether the context tracks
    /// them. Every expectation is worked out from the seeded units, never from the read under test.
    /// </summary>
    public class UnitReadsByConnectionTest : RepositoryAdapterFixture
    {
        private const int CutoffOfTheSecondTeam = 45;

        private static readonly string[] OnlyTheOwnerField = ["Owner"];

        private static readonly string[] TeamsOnTheAskedConnectionInNumberOrder = ["Billing Crew", "Search Crew"];

        private static readonly string[] PortfoliosOnTheAskedConnectionInNumberOrder = ["Mobile App", "Checkout Revamp"];

        private int asked;

        private int other;

        private int unused;

        private List<Team> seededTeams = null!;

        private List<Portfolio> seededPortfolios = null!;

        [SetUp]
        public async Task SeedTwoConnectionsWithTeamsAndPortfoliosAndAThirdUnused()
        {
            var connections = new[] { AConnection("Owner"), AConnection(), AConnection() };
            DatabaseContext.WorkTrackingSystemConnections.AddRange(connections);
            await DatabaseContext.SaveChangesAsync();
            (asked, other, unused) = (connections[0].Id, connections[1].Id, connections[2].Id);

            seededTeams = [ATeam(4, "Search Crew", asked), ATeam(2, "Billing Crew", asked), ATeam(3, "Payments Crew", other)];
            seededTeams[1].DoneItemsCutoffDays = CutoffOfTheSecondTeam;
            seededPortfolios = [APortfolio(9, "Checkout Revamp", asked), APortfolio(6, "Platform Move", other), APortfolio(7, "Mobile App", asked)];
            DatabaseContext.Teams.AddRange(seededTeams);
            DatabaseContext.Portfolios.AddRange(seededPortfolios);
            await DatabaseContext.SaveChangesAsync();
        }

        [Test]
        public void Teams_stored_on_a_connection_are_only_its_teams_with_its_fields_loaded_and_not_tracked()
        {
            using var context = AFreshContext();

            var found = Teams(context).StoredOnConnection(asked);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(found.Select(team => team.Id), Is.EquivalentTo(seededTeams.Where(team => team.WorkTrackingSystemConnectionId == asked).Select(team => team.Id)));
                Assert.That(found.Select(team => context.Entry(team).State), Is.All.EqualTo(EntityState.Detached));
                Assert.That(found.Select(team => team.WorkTrackingSystemConnection.AdditionalFieldDefinitions.Select(field => field.Reference)), Is.All.EqualTo(OnlyTheOwnerField));
            }
        }

        [Test]
        public void Portfolios_stored_on_a_connection_are_only_its_portfolios_with_its_fields_loaded_and_not_tracked()
        {
            using var context = AFreshContext();

            var found = Portfolios(context).StoredOnConnection(asked);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(found.Select(portfolio => portfolio.Id), Is.EquivalentTo(seededPortfolios.Where(portfolio => portfolio.WorkTrackingSystemConnectionId == asked).Select(portfolio => portfolio.Id)));
                Assert.That(found.Select(portfolio => context.Entry(portfolio).State), Is.All.EqualTo(EntityState.Detached));
                Assert.That(found.Select(portfolio => portfolio.WorkTrackingSystemConnection.AdditionalFieldDefinitions.Select(field => field.Reference)), Is.All.EqualTo(OnlyTheOwnerField));
            }
        }

        [Test]
        public void The_fields_owned_on_a_connection_name_its_units_in_number_order()
        {
            using var context = AFreshContext();

            var teams = Teams(context).OwnedFieldsOnConnection(asked);
            var portfolios = Portfolios(context).OwnedFieldsOnConnection(asked);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams.Select(owned => owned.Name), Is.EqualTo(TeamsOnTheAskedConnectionInNumberOrder));
                Assert.That(teams.Select(owned => owned.OwnFieldIds), Is.All.EqualTo(new int?[] { null }));
                Assert.That(portfolios.Select(owned => owned.Name), Is.EqualTo(PortfoliosOnTheAskedConnectionInNumberOrder));
                Assert.That(portfolios.Select(owned => owned.OwnFieldIds), Is.All.EqualTo(new int?[] { null, null, null, null }));
            }
        }

        [Test]
        public void A_connection_has_units_on_it_only_when_a_unit_is_stored_on_it()
        {
            using var context = AFreshContext();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Teams(context).AnyOnConnection(other), Is.True);
                Assert.That(Teams(context).AnyOnConnection(unused), Is.False);
                Assert.That(Portfolios(context).AnyOnConnection(other), Is.True);
                Assert.That(Portfolios(context).AnyOnConnection(unused), Is.False);
            }
        }

        [Test]
        public void The_units_are_counted_per_connection_they_are_stored_on()
        {
            using var context = AFreshContext();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Teams(context).CountsByConnection(), Is.EquivalentTo(new Dictionary<int, int> { [asked] = 2, [other] = 1 }));
                Assert.That(Portfolios(context).CountsByConnection(), Is.EquivalentTo(new Dictionary<int, int> { [asked] = 2, [other] = 1 }));
            }
        }

        [Test]
        public void Every_unit_is_named_with_its_cutoff_in_number_order()
        {
            using var context = AFreshContext();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Teams(context).NamesAndCutoffs(), Is.EqualTo(seededTeams.OrderBy(team => team.Id).Select(team => new UnitNameAndCutoff(UnitId.ForTeam(team.Id), team.Name, team.DoneItemsCutoffDays))));
                Assert.That(Teams(context).NamesAndCutoffs()[0].DoneItemsCutoffDays, Is.EqualTo(CutoffOfTheSecondTeam));
                Assert.That(Portfolios(context).NamesAndCutoffs(), Is.EqualTo(seededPortfolios.OrderBy(portfolio => portfolio.Id).Select(portfolio => new UnitNameAndCutoff(UnitId.ForPortfolio(portfolio.Id), portfolio.Name, portfolio.DoneItemsCutoffDays))));
            }
        }

        [Test]
        public void Every_unit_is_read_tracked_and_without_its_connection()
        {
            using var context = AFreshContext();

            var teams = Teams(context).AllWithoutIncludes();
            var portfolios = Portfolios(context).AllWithoutIncludes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams.Select(team => team.Id), Is.EquivalentTo(seededTeams.Select(team => team.Id)));
                Assert.That(teams.Select(team => context.Entry(team).State), Is.All.EqualTo(EntityState.Unchanged));
                Assert.That(teams.Select(team => context.Entry(team).Reference(owner => owner.WorkTrackingSystemConnection).IsLoaded), Is.All.False);
                Assert.That(portfolios.Select(portfolio => portfolio.Id), Is.EquivalentTo(seededPortfolios.Select(portfolio => portfolio.Id)));
                Assert.That(portfolios.Select(portfolio => context.Entry(portfolio).State), Is.All.EqualTo(EntityState.Unchanged));
                Assert.That(portfolios.Select(portfolio => context.Entry(portfolio).Reference(owner => owner.WorkTrackingSystemConnection).IsLoaded), Is.All.False);
            }
        }

        private static TeamRepository Teams(LighthouseAppContext context) => new(context, NullLogger<TeamRepository>.Instance);

        private static PortfolioRepository Portfolios(LighthouseAppContext context) => new(context, NullLogger<PortfolioRepository>.Instance);

        private static WorkTrackingSystemConnection AConnection(params string[] fields)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.AdditionalFieldDefinitions.AddRange(fields.Select(field => new AdditionalFieldDefinition { DisplayName = field, Reference = field }));
            return connection;
        }

        private static Team ATeam(int number, string name, int connectionId)
            => new() { Id = number, Name = name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = PAY" };

        private static Portfolio APortfolio(int number, string name, int connectionId)
            => new() { Id = number, Name = name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = PAY" };
    }
}
