using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// What a unit's refresh asked its tracker for is kept, so the next refresh, in its own request, can tell whether
    /// the query changed.
    /// </summary>
    [TestFixture]
    public class UnitFetchStateStoreTest
    {
        private const string WhatTheFirstRefreshAskedFor = "project = ALPHA";

        private const string WhatTheNextRefreshAskedFor = "project = ALPHA AND type = Story";

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private async Task<UnitId> AStoredTeam()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            var team = new Team { Name = "Alpha", WorkTrackingSystemConnectionId = connection.Id };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            return UnitId.ForTeam(team.Id);
        }

        private async Task Refreshed(UnitId unit, string fingerprint)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await new UnitFetchStateStore(context).Record(unit, fingerprint, CancellationToken.None);
            await context.SaveChangesAsync();
        }

        private async Task<string?> WhatTheLastRefreshAskedFor(UnitId unit)
        {
            using var scope = harness.NewScope();
            return await new UnitFetchStateStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).LastFetched(unit, CancellationToken.None);
        }

        [Test]
        public async Task The_first_refresh_of_a_unit_is_read_back_by_the_next_one()
        {
            var team = await AStoredTeam();

            await Refreshed(team, WhatTheFirstRefreshAskedFor);

            Assert.That(await WhatTheLastRefreshAskedFor(team), Is.EqualTo(WhatTheFirstRefreshAskedFor),
                "The first refresh of the Team was not kept, so every later refresh would take its query for a changed one.");
        }

        [Test]
        public async Task A_later_refresh_replaces_what_the_unit_asked_for_before()
        {
            var team = await AStoredTeam();
            await Refreshed(team, WhatTheFirstRefreshAskedFor);

            await Refreshed(team, WhatTheNextRefreshAskedFor);

            Assert.That(await WhatTheLastRefreshAskedFor(team), Is.EqualTo(WhatTheNextRefreshAskedFor),
                "The Team still holds what its first refresh asked for, so the next refresh compares against an old query.");
        }
    }
}
