using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>
    /// What one person may do, worked out from the rows they hold on units and the rules of their groups. A rule only
    /// adds: the role on a unit is the higher of the person's own role there and every rule that reaches it, and the
    /// System role comes from the System row alone. A role on one unit gives nothing on any other unit, on any level.
    /// </summary>
    [TestFixture]
    public class EffectiveAccessTest
    {
        private const int Number = 1;

        private static readonly UnitId TeamA = UnitId.ForTeam(1);

        private static readonly UnitId TeamB = UnitId.ForTeam(2);

        private static readonly UnitId PortfolioP = UnitId.ForPortfolio(7);

        private static readonly int[] EveryLevel = [1, 2, 3];

        private static readonly PermissionRule ViewerOnAll = new(PermissionScope.AllUnits, UserRole.Viewer);

        private static readonly PermissionRule SystemAdminRow = new(PermissionScope.TheOrganisation, UserRole.SystemAdmin);

        [Test]
        public void No_row_gives_nothing()
        {
            var access = EffectiveAccess.Resolve([], []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.CanRead(TeamA), Is.False, "WHAT: a person with no row reads a Team. WHY: access is opt-in. HOW: answer none without a row.");
                Assert.That(access.IsSystemAdmin, Is.False, "WHAT: a person with no row is a System Admin. WHY: access is opt-in. HOW: answer none without a row.");
            }
        }

        [Test]
        public void A_Viewer_rule_alone_reads_every_Team_and_Portfolio_and_writes_none()
        {
            var access = EffectiveAccess.Resolve([], [ViewerOnAll]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.CanRead(TeamA), Is.True, "WHAT: Viewer on all does not read Team A. WHY: the rule reaches every Team. HOW: answer RoleOn from the rules that reach the unit.");
                Assert.That(access.CanRead(PortfolioP), Is.True, "WHAT: Viewer on all does not read the Portfolio. WHY: the rule reaches every Portfolio. HOW: as above.");
                Assert.That(access.CanWrite(TeamA), Is.False, "WHAT: Viewer on all writes a Team. WHY: Viewer is below Admin. HOW: a Viewer reach never writes.");
                Assert.That(access.IsSystemAdmin, Is.False, "WHAT: a rule-only person is a System Admin. WHY: rules never change the System role. HOW: resolve the System role from the System row only.");
            }
        }

        [Test]
        public void A_unit_role_above_the_rule_wins_on_its_unit_and_the_rule_reaches_the_rest()
        {
            var access = EffectiveAccess.Resolve([On(TeamA, UserRole.UnitAdmin)], [ViewerOnAll]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.CanWrite(TeamA), Is.True, "WHAT: an Admin of Team A lost the write once a Viewer rule reached them. WHY: a rule only adds. HOW: take the higher of the unit role and the rule.");
                Assert.That(access.CanRead(TeamB), Is.True, "WHAT: Team B is not readable. WHY: the Viewer rule reaches it. HOW: as above.");
                Assert.That(access.CanWrite(TeamB), Is.False, "WHAT: Team B is writable. WHY: only Team A has an admin role. HOW: as above.");
            }
        }

        [Test]
        public void A_Viewer_on_a_Team_plus_a_Viewer_rule_stays_Viewer()
        {
            var access = EffectiveAccess.Resolve([On(TeamA, UserRole.Viewer)], [ViewerOnAll]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.CanRead(TeamA), Is.True, "WHAT: Viewer on Team A plus the rule cannot read Team A. WHY: both give Viewer. HOW: take the higher of both.");
                Assert.That(access.CanWrite(TeamA), Is.False, "WHAT: two Viewer grants became a write. WHY: the higher of two Viewers is Viewer. HOW: compare by role priority, never add.");
            }
        }

        [TestCaseSource(nameof(EveryUnitRole))]
        public void Adding_a_Viewer_rule_never_lowers_an_answer(int level, UserRole role)
        {
            var unit = UnitOn(level);
            var without = EffectiveAccess.Resolve([Stored(level, role)], []);
            var with = EffectiveAccess.Resolve([Stored(level, role)], [ViewerOnAll]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(with.CanRead(unit), Is.GreaterThanOrEqualTo(without.CanRead(unit)).And.True, $"WHAT: {role} on level {level} reads less once a Viewer rule is added. WHY: a rule only adds, and Viewer on all reads every unit. HOW: take the higher role.");
                Assert.That(with.CanWrite(unit), Is.EqualTo(without.CanWrite(unit)), $"WHAT: the write answer of {role} on level {level} changed when a Viewer rule was added. WHY: Viewer neither adds nor removes a write. HOW: take the higher role.");
            }
        }

        [Test]
        public void A_role_that_does_not_belong_to_the_unit_type_gives_no_read_there()
        {
            var access = EffectiveAccess.Resolve([PermissionRule.FromStored(PermissionScopeType.Team, 1, Number, UserRole.PortfolioAdmin)], []);

            Assert.That(access.CanRead(TeamA), Is.False, "WHAT: an old Portfolio Admin row stored on a Team reads that Team. WHY: an old admin role of the other kind of unit grants nothing, as before. HOW: read the row through StoredRole.Read, which maps only the matching old admin role to Admin.");
        }

        [Test]
        public void Neither_a_row_nor_a_rule_gives_access_on_a_scope_that_is_not_a_Team_or_Portfolio()
        {
            var aRowOnNoUnit = PermissionRule.FromStored(PermissionScopeType.Team, null, null, UserRole.Viewer);

            var access = EffectiveAccess.Resolve([aRowOnNoUnit], [ViewerOnAll]);

            Assert.That(access.IsSystemAdmin, Is.False, "WHAT: a row naming no unit, or a rule for every Team and Portfolio, gives the System role. WHY: a rule reaches Teams and Portfolios only, and a row without a unit is no unit role. HOW: give a rule's role on Teams and Portfolios only, and skip rows that name no unit.");
        }

        [Test]
        public void The_System_role_comes_from_the_System_row_alone()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(EffectiveAccess.Resolve([SystemAdminRow], []).IsSystemAdmin, Is.True, "WHAT: a System Admin without rules is not System Admin. WHY: the System row decides. HOW: keep the System role apart from unit reach.");
                Assert.That(EffectiveAccess.Resolve([SystemAdminRow], [ViewerOnAll]).IsSystemAdmin, Is.True, "WHAT: a rule took the System role away. WHY: rules never change it. HOW: as above.");
            }
        }

        [Test]
        public void The_highest_System_row_decides_whatever_order_the_rows_come_in()
        {
            var viewerRow = new PermissionRule(PermissionScope.TheOrganisation, UserRole.Viewer);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(EffectiveAccess.Resolve([SystemAdminRow, viewerRow], []).IsSystemAdmin, Is.True, "WHAT: a lower System row read after System Admin took the role away. WHY: the highest System role counts. HOW: keep the higher role while reading the rows.");
                Assert.That(EffectiveAccess.Resolve([viewerRow, SystemAdminRow], []).IsSystemAdmin, Is.True, "WHAT: System Admin read after a lower System row was lost. WHY: the highest System role counts. HOW: as above.");
            }
        }

        [Test]
        public void A_System_Admins_key_keeps_every_row_it_is_limited_to()
        {
            var key = EffectiveAccess.Resolve([SystemAdminRow], []).LimitedTo([On(TeamA, UserRole.Viewer)]);

            Assert.That(key.CanRead(TeamA), Is.True, "WHAT: a System Admin's key limited to Viewer on Team A cannot read it. WHY: a System Admin covers every row a key can be limited to. HOW: keep every key row for a System Admin owner.");
        }

        [Test]
        public void A_key_keeps_only_the_unit_rows_its_owner_covers()
        {
            var owner = EffectiveAccess.Resolve([On(TeamA, UserRole.UnitAdmin)], []);

            var key = owner.LimitedTo(
            [
                On(TeamA, UserRole.UnitAdmin),
                On(TeamB, UserRole.Viewer),
                SystemAdminRow,
            ]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(key.CanWrite(TeamA), Is.True, "WHAT: the key lost the Admin row its owner holds. WHY: a key keeps what its owner covers. HOW: keep a key row the owner's role on that unit covers.");
                Assert.That(key.CanRead(TeamB), Is.False, "WHAT: the key reads a Team its owner cannot. WHY: a key never reaches beyond its owner. HOW: drop a key row on a unit the owner holds nothing on.");
                Assert.That(key.IsSystemAdmin, Is.False, "WHAT: the key of a Team's Admin became System Admin. WHY: a row on no unit is covered only by a System Admin owner. HOW: drop a key row that names no unit unless the owner is System Admin.");
            }
        }

        // A role stored on a unit of the other kind, or System Admin stored on a unit, gives nothing on that unit, so a
        // key its holder limits to that unit must get nothing there either, however high the stored role ranks.
        [TestCase(1, UserRole.PortfolioAdmin, UserRole.Viewer, false, false)]
        [TestCase(1, UserRole.PortfolioAdmin, UserRole.TeamAdmin, false, false)]
        [TestCase(1, UserRole.SystemAdmin, UserRole.Viewer, false, false)]
        [TestCase(1, UserRole.SystemAdmin, UserRole.TeamAdmin, false, false)]
        [TestCase(1, UserRole.TeamAdmin, UserRole.Viewer, true, false)]
        [TestCase(1, UserRole.TeamAdmin, UserRole.TeamAdmin, true, true)]
        [TestCase(1, UserRole.UnitAdmin, UserRole.UnitAdmin, true, true)]
        [TestCase(1, UserRole.Viewer, UserRole.UnitAdmin, false, false)]
        [TestCase(2, UserRole.TeamAdmin, UserRole.Viewer, false, false)]
        [TestCase(2, UserRole.TeamAdmin, UserRole.PortfolioAdmin, false, false)]
        [TestCase(2, UserRole.SystemAdmin, UserRole.Viewer, false, false)]
        [TestCase(2, UserRole.SystemAdmin, UserRole.PortfolioAdmin, false, false)]
        [TestCase(2, UserRole.PortfolioAdmin, UserRole.Viewer, true, false)]
        [TestCase(2, UserRole.PortfolioAdmin, UserRole.PortfolioAdmin, true, true)]
        [TestCase(2, UserRole.UnitAdmin, UserRole.UnitAdmin, true, true)]
        [TestCase(2, UserRole.Viewer, UserRole.UnitAdmin, false, false)]
        [TestCase(3, UserRole.TeamAdmin, UserRole.Viewer, false, false)]
        [TestCase(3, UserRole.TeamAdmin, UserRole.PortfolioAdmin, false, false)]
        [TestCase(3, UserRole.SystemAdmin, UserRole.Viewer, false, false)]
        [TestCase(3, UserRole.SystemAdmin, UserRole.PortfolioAdmin, false, false)]
        [TestCase(3, UserRole.PortfolioAdmin, UserRole.Viewer, true, false)]
        [TestCase(3, UserRole.PortfolioAdmin, UserRole.PortfolioAdmin, true, true)]
        [TestCase(3, UserRole.UnitAdmin, UserRole.UnitAdmin, true, true)]
        [TestCase(3, UserRole.Viewer, UserRole.UnitAdmin, false, false)]
        public void A_key_reaches_a_unit_only_as_far_as_its_owners_role_there_gives(int level, UserRole ownerRole, UserRole keyRole, bool keyReads, bool keyWrites)
        {
            var unit = UnitOn(level);
            var key = KeyOf([Stored(level, ownerRole)], Stored(level, keyRole));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(key.CanRead(unit), Is.EqualTo(keyReads), $"WHAT: a key limited to {keyRole} on level {level}, whose owner holds {ownerRole} there, answers read={!keyReads}. WHY: a key reaches a unit only at a role its owner's role on that unit gives there, and {ownerRole} on level {level} gives {(keyReads ? "at least" : "nothing toward")} {keyRole}. HOW: judge the owner's role on the unit by what it gives on a unit, as the owner's own read is judged, not by its general rank.");
                Assert.That(key.CanWrite(unit), Is.EqualTo(keyWrites), $"WHAT: a key limited to {keyRole} on level {level}, whose owner holds {ownerRole} there, answers write={!keyWrites}. WHY: a key never administers a unit its owner does not administer, and never loses what its owner covers. HOW: as above.");
            }
        }

        [Test]
        public void The_same_key_follows_its_owners_role_on_the_Team_as_it_changes()
        {
            var keyRow = On(TeamA, UserRole.UnitAdmin);

            var whileOwnerAdministers = KeyOf([On(TeamA, UserRole.UnitAdmin)], keyRow);
            var afterOwnerIsLoweredToViewer = KeyOf([On(TeamA, UserRole.Viewer)], keyRow);
            var afterOwnerLosesTheTeam = KeyOf([], keyRow);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(whileOwnerAdministers.CanWrite(TeamA), Is.True, "WHAT: an Admin key of an Admin owner cannot write the Team. WHY: the owner's role covers the key. HOW: keep a key row the owner's role on that unit gives.");
                Assert.That(afterOwnerIsLoweredToViewer.CanWrite(TeamA), Is.False, "WHAT: an Admin key still writes after its owner was lowered to Viewer. WHY: a key never acts above its owner's current role on the unit. HOW: judge the key against the owner's role as it is now.");
                Assert.That(afterOwnerLosesTheTeam.CanRead(TeamA), Is.False, "WHAT: a key still reads a Team its owner no longer holds. WHY: a key reaches nothing its owner does not. HOW: drop a key row on a unit the owner holds nothing on.");
            }
        }

        [TestCaseSource(nameof(EveryOwnerAndKeyRoleOnAUnit))]
        public void A_key_never_reads_or_writes_a_unit_its_owner_cannot(int level, UserRole? ownerRole, UserRole keyRole)
        {
            var unit = UnitOn(level);
            PermissionRule[] ownerRows = ownerRole is { } role ? [Stored(level, role)] : [];
            var owner = EffectiveAccess.Resolve(ownerRows, []);

            var key = owner.LimitedTo([Stored(level, keyRole)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(!key.CanRead(unit) || owner.CanRead(unit), Is.True, $"WHAT: a key limited to {keyRole} on level {level} reads it while its owner, holding {ownerRole?.ToString() ?? "nothing"} there, cannot. WHY: a key never reaches beyond its owner. HOW: judge the owner's role on the unit by what it gives on a unit.");
                Assert.That(!key.CanWrite(unit) || owner.CanWrite(unit), Is.True, $"WHAT: a key limited to {keyRole} on level {level} writes it while its owner, holding {ownerRole?.ToString() ?? "nothing"} there, cannot. WHY: a key never reaches beyond its owner. HOW: as above.");
            }
        }

        [TestCase(1, TestName = "Admin of a Team gives nothing on another unit numbered alike")]
        [TestCase(2, TestName = "Admin of a level 2 unit gives nothing on another unit numbered alike")]
        [TestCase(3, TestName = "Admin of a level 3 unit gives nothing on another unit numbered alike")]
        public void A_role_on_one_unit_gives_nothing_on_a_unit_of_another_level(int level)
        {
            var access = EffectiveAccess.Resolve([On(UnitOn(level), UserRole.UnitAdmin)], []);

            var elsewhere = EveryLevel.Where(other => other != level).Select(UnitOn).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(access.CanWrite(UnitOn(level)), Is.True, $"WHAT: Admin of level {level} unit {Number} cannot write it. WHY: a unit role gives its role on its own unit. HOW: key unit roles by the unit's level and number.");
                Assert.That(elsewhere.Where(access.CanRead), Is.Empty, $"WHAT: Admin of level {level} unit {Number} reads a unit with the same number on another level. WHY: a role on one unit gives nothing on any unit below or above. HOW: key unit roles by the unit's level and number, not by the number alone.");
            }
        }

        private static PermissionRule On(UnitId unit, UserRole role) => new(PermissionScope.On(unit), role);

        private static UnitId UnitOn(int level) => new(LevelId.FromNumber(level), Number);

        // A row as the database stores it: the leaf unit's rows say Team, every upper unit's rows say Portfolio.
        private static PermissionRule Stored(int level, UserRole role)
            => PermissionRule.FromStored(level == 1 ? PermissionScopeType.Team : PermissionScopeType.Portfolio, level, Number, role);

        private static EffectiveAccess KeyOf(PermissionRule[] ownerRows, PermissionRule keyRow)
        {
            return EffectiveAccess.Resolve(ownerRows, []).LimitedTo([keyRow]);
        }

        private static IEnumerable<TestCaseData> EveryOwnerAndKeyRoleOnAUnit()
            => from level in EveryLevel
               from ownerRole in Enum.GetValues<UserRole>().Select(role => (UserRole?)role).Append(null)
               from keyRole in Enum.GetValues<UserRole>()
               select new TestCaseData(level, ownerRole, keyRole);

        private static IEnumerable<TestCaseData> EveryUnitRole()
            => from level in EveryLevel
               from role in Enum.GetValues<UserRole>().Where(role => role != UserRole.SystemAdmin)
               select new TestCaseData(level, role);
    }
}
