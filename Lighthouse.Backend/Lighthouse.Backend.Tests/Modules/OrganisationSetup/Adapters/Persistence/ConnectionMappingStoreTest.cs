using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>The stored item types per level of each connection: read, staged, saved and read back over a database of the test's own.</summary>
    [TestFixture]
    public class ConnectionMappingStoreTest
    {
        private static readonly string[] Story = ["Story"];
        private static readonly string[] Epic = ["Epic"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private async Task<int> AStoredConnection()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            return connection.Id;
        }

        private async Task<T> InAScope<T>(Func<ConnectionMappingStore, LighthouseAppContext, Task<T>> act)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return await act(new ConnectionMappingStore(context, new OrganisationStructureStore(context)), context);
        }

        private static ConnectionMapping Written(int connectionId, string[] team, string[]? portfolio = null)
        {
            var types = new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = team };
            var origins = new Dictionary<LevelId, MappingOrigin> { [LevelId.Team] = MappingOrigin.WrittenByAdmin };
            if (portfolio is not null)
            {
                types[LevelId.Portfolio] = portfolio;
                origins[LevelId.Portfolio] = MappingOrigin.FilledFromUnits;
            }

            return ConnectionMapping.From(connectionId, types, origins);
        }

        [Test]
        public async Task An_unmapped_connection_reads_as_its_create_defaults_and_a_peek_stages_nothing()
        {
            var connection = await AStoredConnection();

            var (mapping, staged) = await InAScope(async (store, context) => (await store.Peek(connection, CancellationToken.None), context.ConnectionMappings.Local.Count));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.TypesOn(LevelId.Portfolio), Is.EqualTo(Epic));
                Assert.That(mapping.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.CreateDefaults));
                Assert.That(staged, Is.Zero);
            }
        }

        [Test]
        public async Task A_connection_that_does_not_exist_has_no_mapping()
        {
            await Assert.ThatAsync(() => InAScope((store, _) => store.Peek(404, CancellationToken.None)),
                Throws.InvalidOperationException.With.Message.Contains("Connection 404 does not exist"));
        }

        [Test]
        public async Task A_saved_mapping_reads_back_in_a_new_unit_of_work_with_its_origins()
        {
            var connection = await AStoredConnection();
            await InAScope(async (store, _) => { await store.Save(Written(connection, Story, Epic), CancellationToken.None); return 0; });

            var read = await InAScope((store, _) => store.Peek(connection, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.TypesOn(LevelId.Team), Is.EqualTo(Story));
                Assert.That(read.TypesOn(LevelId.Portfolio), Is.EqualTo(Epic));
                Assert.That(read.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.WrittenByAdmin));
                Assert.That(read.OriginOf(LevelId.Portfolio), Is.EqualTo(MappingOrigin.FilledFromUnits));
            }
        }

        [Test]
        public async Task A_version_a_read_answered_takes_each_of_its_levels_once()
        {
            var connection = await AStoredConnection();
            await InAScope(async (store, _) => { await store.Save(Written(connection, Story, Epic), CancellationToken.None); return 0; });
            var version = (await InAScope((store, _) => store.LoadForChange(connection, CancellationToken.None))).Version;
            LevelId[] both = [LevelId.Team, LevelId.Portfolio];

            var first = await InAScope((store, _) => store.TakeIfUnchanged(connection, both, version, CancellationToken.None));
            var second = await InAScope((store, _) => store.TakeIfUnchanged(connection, both, version, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first, Is.True, "The first write sent with the version it read takes its rows.");
                Assert.That(second, Is.False, "A second write sent with the same version read rows the first one changed.");
            }
        }

        [Test]
        public async Task A_level_read_without_a_row_is_taken_only_while_it_still_has_none()
        {
            var connection = await AStoredConnection();
            var nothingStored = await InAScope((store, _) => store.LoadForChange(connection, CancellationToken.None));
            await InAScope(async (store, _) => { await store.Save(Written(connection, Story), CancellationToken.None); return 0; });
            var teamOnly = (await InAScope((store, _) => store.LoadForChange(connection, CancellationToken.None))).Version;

            var levelAboveStillEmpty = await InAScope((store, _) => store.TakeIfUnchanged(connection, [LevelId.Portfolio], teamOnly, CancellationToken.None));
            var teamLevelNowStored = await InAScope((store, _) => store.TakeIfUnchanged(connection, [LevelId.Team], nothingStored.Version, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nothingStored.Version, Is.EqualTo(MappingVersion.NothingStored));
                Assert.That(levelAboveStillEmpty, Is.True);
                Assert.That(teamLevelNowStored, Is.False, "A row written since the read was not seen by the write.");
            }
        }

        [Test]
        public async Task Confirming_a_level_read_in_this_unit_of_work_writes_its_token_back_and_leaves_the_other_level_alone()
        {
            var connection = await AStoredConnection();
            await InAScope(async (store, _) => { await store.Save(Written(connection, Story, Epic), CancellationToken.None); return 0; });

            var confirmed = await InAScope(async (store, context) =>
            {
                await store.ForConnection(connection, CancellationToken.None);
                await store.ConfirmUnchanged(connection, LevelId.Team, CancellationToken.None);
                return context.ChangeTracker.Entries<ConnectionLevelMappingRecord>()
                    .Where(entry => entry.Property(record => record.ConcurrencyToken).IsModified)
                    .Select(entry => entry.Entity.LevelKey)
                    .ToList();
            });

            Assert.That(confirmed, Is.EqualTo(new[] { LevelId.Team.Id }));
        }

        [Test]
        public async Task Asking_for_the_mapping_of_an_unmapped_connection_stages_its_create_defaults_once()
        {
            var connection = await AStoredConnection();

            var staged = await InAScope(async (store, context) =>
            {
                await store.ForConnection(connection, CancellationToken.None);
                await store.ForConnection(connection, CancellationToken.None);
                return context.ConnectionMappings.Local.Count;
            });

            Assert.That(staged, Is.EqualTo(1));
        }

        [Test]
        public async Task A_staged_mapping_is_what_the_same_unit_of_work_reads_before_it_is_saved()
        {
            var connection = await AStoredConnection();

            var read = await InAScope(async (store, _) =>
            {
                await store.Stage(Written(connection, Story), CancellationToken.None);
                return await store.Peek(connection, CancellationToken.None);
            });

            Assert.That(read.TypesOn(LevelId.Team), Is.EqualTo(Story));
        }

        [Test]
        public async Task Saving_again_drops_a_level_the_mapping_no_longer_lists_and_keeps_a_changed_origin()
        {
            var connection = await AStoredConnection();
            await InAScope(async (store, _) => { await store.Save(Written(connection, Story, Epic), CancellationToken.None); return 0; });
            var again = ConnectionMapping.From(
                connection,
                new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = Story },
                new Dictionary<LevelId, MappingOrigin> { [LevelId.Team] = MappingOrigin.FilledFromUnits });
            await InAScope(async (store, _) => { await store.Save(again, CancellationToken.None); return 0; });

            var all = await InAScope((store, _) => store.All(CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(all.Single().MappedLevels, Is.EqualTo(new[] { LevelId.Team }));
                Assert.That(all.Single().OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.FilledFromUnits));
            }
        }

        [Test]
        public async Task All_lists_the_mappings_by_connection()
        {
            var first = await AStoredConnection();
            var second = await AStoredConnection();
            await InAScope(async (store, _) => { await store.Save(Written(second, Epic), CancellationToken.None); return 0; });
            await InAScope(async (store, _) => { await store.Save(Written(first, Story), CancellationToken.None); return 0; });

            var all = await InAScope((store, _) => store.All(CancellationToken.None));

            Assert.That(all.Select(mapping => mapping.ConnectionId), Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public async Task A_row_whose_origin_cannot_be_read_is_held_to_its_list()
        {
            var connection = await AStoredConnection();
            await InAScope(async (store, _) => { await store.Save(Written(connection, Story), CancellationToken.None); return 0; });
            await InAScope(async (_, context) =>
            {
                var row = await context.Set<ConnectionLevelMappingRecord>().SingleAsync();
                row.Origin = "NotAnOrigin";
                return await context.SaveChangesAsync();
            });

            var read = await InAScope((store, _) => store.Peek(connection, CancellationToken.None));

            Assert.That(read.OriginOf(LevelId.Team), Is.EqualTo(MappingOrigin.FilledFromUnits));
        }

        [Test]
        public async Task A_sweep_from_an_older_read_removes_only_the_rows_it_saw_and_keeps_a_row_written_since()
        {
            var connection = await AStoredConnection();
            var outOfReach = new LevelId(3);
            await InAScope(async (store, _) => { await store.Save(WrittenOn(connection, LevelId.Team, outOfReach), CancellationToken.None); return 0; });
            var seen = (await InAScope((store, _) => store.All(CancellationToken.None))).Single();
            LevelId[] seenOutOfReach = [.. seen.MappedLevels.Where(level => level == outOfReach)];
            await InAScope(async (store, _) => { await store.Save(WrittenOn(connection, LevelId.Team, outOfReach, LevelId.Portfolio), CancellationToken.None); return 0; });

            await InAScope(async (store, _) => { await store.DeleteRowsOn(connection, seenOutOfReach, CancellationToken.None); return 0; });

            var left = (await InAScope((store, _) => store.All(CancellationToken.None))).Single().MappedLevels;
            Assert.That(left, Is.EquivalentTo(new[] { LevelId.Team, LevelId.Portfolio }),
                "WHAT: the sweep deleted a row written after it read the mappings. WHY: it deleted every row outside what it kept, not only the rows it saw out of reach. HOW: delete only the levels the read showed out of reach.");
        }

        private static ConnectionMapping WrittenOn(int connectionId, params LevelId[] levels)
            => ConnectionMapping.From(
                connectionId,
                levels.ToDictionary(level => level, _ => (IReadOnlyList<string>)Story),
                levels.ToDictionary(level => level, _ => MappingOrigin.WrittenByAdmin));

        [Test]
        public async Task A_version_no_read_answered_takes_no_row()
        {
            var connection = await AStoredConnection();

            var taken = await InAScope((store, _) => store.TakeIfUnchanged(connection, [LevelId.Team], "not-a-version", CancellationToken.None));

            Assert.That(taken, Is.False,
                "WHAT: a write sent with a version no read answered took the Team row. WHY: the write was not decided on any mapping the admin saw. HOW: take no row for a version that does not parse.");
        }
    }
}
