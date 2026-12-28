using System.Data.Common;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Every stored row that belongs to a unit also says the number of that unit's level: 1 for a Team, 2 for the level
    /// above, and nothing for a row that belongs to no unit. Rows say it from the moment they are written, and a unit still
    /// gets one history row a day.
    /// </summary>
    [TestFixture]
    public class RowsSayTheLevelOfTheirUnitTest
    {
        private static readonly DateTime At = new(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);

        private static readonly DateOnly Day = new(2026, 11, 27);

        private static readonly IReadOnlyList<RowsOfATable> Tables =
        [
            new("BlockedCountSnapshots", "OwnerType", new() { ["0"] = "Team", ["1"] = "Portfolio" }),
            new("PercentilesOverTimeSnapshots", "OwnerType", new() { ["0"] = "Team", ["1"] = "Portfolio" }),
            new("ProcessBehaviorSnapshots", "OwnerType", new() { ["0"] = "Team", ["1"] = "Portfolio" }),
            new("WithinSleSnapshots", "OwnerType", new() { ["0"] = "Team", ["1"] = "Portfolio" }),
            new("UserPermissions", "ScopeType", new() { ["0"] = "System", ["1"] = "Team", ["2"] = "Portfolio", ["3"] = "AllUnits" }),
            new("RbacGroupMappings", "ScopeType", new() { ["0"] = "System", ["1"] = "Team", ["2"] = "Portfolio", ["3"] = "AllUnits" }),
            new("ApiKeyPermissions", "ScopeType", new() { ["0"] = "System", ["1"] = "Team", ["2"] = "Portfolio", ["3"] = "AllUnits" }),
            new("RefreshLogs", "Type", new() { ["0"] = "Team", ["1"] = "Portfolio", ["2"] = "Forecast" }),
            new("UnitTypeLossNotices", "StoredKind", new() { ["Team"] = "Team", ["Portfolio"] = "Portfolio" }),
        ];

        /// <summary>The level number each kind of row carries, written down from the rule: Teams 1, the level above 2, a forecast log 2, a system-wide or all-units row none.</summary>
        private static readonly IReadOnlyList<string> ExpectedLevels =
        [
            "BlockedCountSnapshots Team: 1",
            "BlockedCountSnapshots Portfolio: 2",
            "PercentilesOverTimeSnapshots Team: 1",
            "PercentilesOverTimeSnapshots Portfolio: 2",
            "ProcessBehaviorSnapshots Team: 1",
            "ProcessBehaviorSnapshots Portfolio: 2",
            "WithinSleSnapshots Team: 1",
            "WithinSleSnapshots Portfolio: 2",
            "UserPermissions System: none",
            "UserPermissions Team: 1",
            "UserPermissions Portfolio: 2",
            "UserPermissions AllUnits: none",
            "RbacGroupMappings System: none",
            "RbacGroupMappings Team: 1",
            "RbacGroupMappings Portfolio: 2",
            "RbacGroupMappings AllUnits: none",
            "ApiKeyPermissions System: none",
            "ApiKeyPermissions Team: 1",
            "ApiKeyPermissions Portfolio: 2",
            "ApiKeyPermissions AllUnits: none",
            "RefreshLogs Team: 1",
            "RefreshLogs Portfolio: 2",
            "RefreshLogs Forecast: 2",
            "UnitTypeLossNotices Team: 1",
            "UnitTypeLossNotices Portfolio: 2",
        ];

        private ServicePortHarness? harness;

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness?.Dispose();

        [Test]
        public async Task Rows_written_after_the_upgrade_say_the_level_of_their_unit()
        {
            harness = new ServicePortHarness();

            await WhenARowOfEveryKindIsWritten(harness);

            ThenEveryRowSaysTheLevelOfItsUnit(ReadWhatTheHarnessDatabaseSays(harness));
        }

        [TestCase("BlockedCountSnapshots")]
        [TestCase("PercentilesOverTimeSnapshots")]
        [TestCase("ProcessBehaviorSnapshots")]
        [TestCase("WithinSleSnapshots")]
        public async Task A_unit_keeps_one_history_row_a_day(string table)
        {
            harness = new ServicePortHarness();
            await WhenARowOfEveryKindIsWritten(harness);

            var refusal = await WhenTheSameUnitIsRecordedASecondTimeForTheSameDay(harness, table);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.InstanceOf<DbUpdateException>(), $"WHAT: a second row of {table} for one unit and one day was stored. WHY: a history keeps one row a day per unit, and a second one would count the day twice. HOW: keep the unit, its level and the day unique together.");
                Assert.That(ReadHowManyTeamRowsHold(harness, table), Is.EqualTo(1), $"WHAT: {table} holds a different number of rows for the Team's day than one. WHY: the refused row must leave the first one as it was. HOW: refuse the second row without touching the first.");
            }
        }

        private static async Task WhenARowOfEveryKindIsWritten(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var person = new UserProfile { Subject = "ada@letpeoplework.com", SubjectClaimType = "email", DisplayName = "Ada", CreatedAt = At };
            var key = new ApiKey { Name = "Reads", KeyHash = "hash", Salt = "salt", CreatedByUser = "Ada", CreatedAt = At, ConcurrencyToken = Guid.NewGuid() };
            context.UserProfiles.Add(person);
            context.ApiKeys.Add(key);
            await context.SaveChangesAsync();

            foreach (var unit in new[] { UnitId.ForTeam(7), UnitId.ForPortfolio(5) })
            {
                context.Add(ABlockedCount(unit));
                context.Add(new PercentilesOverTimeSnapshot { OwnerId = unit.Number, OwnerType = StoredUnitKind.OwnerTypeOf(unit), RecordedAt = Day, Horizon = PercentilesOverTimeSnapshot.NoHorizon });
                context.Add(new ProcessBehaviorSnapshot { OwnerId = unit.Number, OwnerType = StoredUnitKind.OwnerTypeOf(unit), RecordedAt = Day, Unpl = 9, Average = 5, Lnpl = 1 });
                context.Add(new WithinSleSnapshot { OwnerId = unit.Number, OwnerType = StoredUnitKind.OwnerTypeOf(unit), RecordedAt = Day, Horizon = 30, ClosedCount = 4, WithinCount = 3, SlePercentile = 85, SleDays = 10 });
                context.Add(new UnitTypeLossNotice { StoredKind = unit.IsTeam ? "Team" : "Portfolio", UnitNumber = unit.Number, LostType = "Bug", RecordedAt = At });
                context.Add(new UserPermission { UserProfileId = person.Id, Role = UserRole.Viewer, ScopeType = StoredUnitKind.PermissionScopeTypeOf(unit), ScopeId = unit.Number, GrantedAt = At });
                context.Add(new RbacGroupMapping { GroupValue = $"group of {unit.Level}", Role = UserRole.Viewer, ScopeType = StoredUnitKind.PermissionScopeTypeOf(unit), ScopeId = unit.Number, ConcurrencyToken = Guid.NewGuid() });
                context.Add(new ApiKeyPermission { ApiKeyId = key.Id, Role = UserRole.Viewer, ScopeType = StoredUnitKind.PermissionScopeTypeOf(unit), ScopeId = unit.Number, GrantedAt = At });
            }

            foreach (var scopeType in new[] { PermissionScopeType.System, PermissionScopeType.AllUnits })
            {
                context.Add(new UserPermission { UserProfileId = person.Id, Role = UserRole.Viewer, ScopeType = scopeType, ScopeId = null, GrantedAt = At });
                context.Add(new RbacGroupMapping { GroupValue = $"group of {scopeType}", Role = UserRole.Viewer, ScopeType = scopeType, ScopeId = null, ConcurrencyToken = Guid.NewGuid() });
                context.Add(new ApiKeyPermission { ApiKeyId = key.Id, Role = UserRole.Viewer, ScopeType = scopeType, ScopeId = null, GrantedAt = At });
            }

            foreach (var type in new[] { RefreshType.Team, RefreshType.Portfolio, RefreshType.Forecast })
            {
                context.Add(new RefreshLog { Type = type, EntityId = 7, EntityName = "Payments", ItemCount = 3, ExecutedAt = At, Success = true });
            }

            await context.SaveChangesAsync();
        }

        private static async Task<Exception?> WhenTheSameUnitIsRecordedASecondTimeForTheSameDay(ServicePortHarness harness, string table)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = UnitId.ForTeam(7);
            var owner = StoredUnitKind.OwnerTypeOf(team);

            context.Add<object>(table switch
            {
                "BlockedCountSnapshots" => ABlockedCount(team),
                "PercentilesOverTimeSnapshots" => new PercentilesOverTimeSnapshot { OwnerId = team.Number, OwnerType = owner, RecordedAt = Day, Horizon = PercentilesOverTimeSnapshot.NoHorizon },
                "ProcessBehaviorSnapshots" => new ProcessBehaviorSnapshot { OwnerId = team.Number, OwnerType = owner, RecordedAt = Day },
                _ => new WithinSleSnapshot { OwnerId = team.Number, OwnerType = owner, RecordedAt = Day, Horizon = 30 },
            });

            try
            {
                await context.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException refusal)
            {
                return refusal;
            }
        }

        private static void ThenEveryRowSaysTheLevelOfItsUnit(IReadOnlyList<string> said)
        {
            Assert.That(
                said,
                Is.EqualTo(ExpectedLevels.Order(StringComparer.Ordinal).ToList()),
                "WHAT: a stored row says a different level than its unit's, or none where it needs one, or a table has no level column. WHY: a row names its unit by level number as well as by kind, so a missing or wrong number would file it under the wrong level once more levels exist. HOW: give each table the level column, fill it from the kind with the Team as 1 and the level above as 2, and leave a system-wide or all-units row without one.");
        }

        private static BlockedCountSnapshot ABlockedCount(UnitId unit) => new() { OwnerId = unit.Number, OwnerType = StoredUnitKind.OwnerTypeOf(unit), RecordedAt = Day, BlockedCount = 2 };

        private static List<string> ReadWhatTheHarnessDatabaseSays(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.GetDbConnection();
            connection.Open();
            return ReadWhatEveryTableSays(connection);
        }

        private static int ReadHowManyTeamRowsHold(ServicePortHarness harness, string table)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.GetDbConnection();
            connection.Open();
            return (int)(long)Scalar(connection, $"SELECT COUNT(*) FROM \"{table}\" WHERE \"OwnerType\" = 0 AND \"OwnerId\" = 7")!;
        }

        private static List<string> ReadWhatEveryTableSays(DbConnection connection)
        {
            var lines = new List<string>();
            foreach (var table in Tables)
            {
                var hasTheColumn = (long)Scalar(connection, $"SELECT COUNT(*) FROM pragma_table_info('{table.Name}') WHERE name = 'LevelId'")! > 0;
                if (!hasTheColumn)
                {
                    lines.Add($"{table.Name}: has no LevelId column");
                    continue;
                }

                using var command = connection.CreateCommand();
                command.CommandText = $"SELECT CAST(\"{table.KindColumn}\" AS TEXT), \"LevelId\" FROM \"{table.Name}\"";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    lines.Add($"{table.Name} {table.KindNames[reader.GetString(0)]}: {(reader.IsDBNull(1) ? "none" : reader.GetValue(1))}");
                }
            }

            return [.. lines.Order(StringComparer.Ordinal)];
        }

        private static object? Scalar(DbConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            return command.ExecuteScalar();
        }

        private sealed record RowsOfATable(string Name, string KindColumn, Dictionary<string, string> KindNames);
    }
}
