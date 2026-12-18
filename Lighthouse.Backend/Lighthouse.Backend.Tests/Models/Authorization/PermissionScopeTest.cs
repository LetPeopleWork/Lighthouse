using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Tests.Models.Authorization
{
    /// <summary>
    /// L7: a permission scope survives storage. Reading a stored row gives one scope, and writing that scope gives the
    /// same kind, level and number back: the organisation and all units carry no level or number, and a unit carries its
    /// own level, so a unit on level 3 is never written as level 2. A stored System row with a number names nothing.
    /// </summary>
    [TestFixture]
    public class PermissionScopeTest
    {
        [TestCase(PermissionScopeType.System, null, null, TestName = "L7 the organisation is stored as System with no level or number and reads back as itself")]
        [TestCase(PermissionScopeType.AllUnits, null, null, TestName = "L7 all units are stored with no level or number and read back as themselves")]
        [TestCase(PermissionScopeType.Team, 1, 7, TestName = "L7 a Team is stored as a Team on the Teams' level and reads back as itself")]
        [TestCase(PermissionScopeType.Portfolio, 2, 5, TestName = "L7 a unit on level 2 is stored as a Portfolio on level 2 and reads back as itself")]
        [TestCase(PermissionScopeType.Portfolio, 3, 6, TestName = "L7 a unit on level 3 is stored as a Portfolio on level 3, not 2, and reads back as itself")]
        public void A_scope_written_to_storage_reads_back_as_the_same_scope(PermissionScopeType kind, int? level, int? number)
        {
            var read = PermissionScope.FromStored(kind, level, number);

            var written = read.ToStored();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(written, Is.EqualTo((kind, level, number)), "WHAT: a scope read from a stored row is written back as another kind, level or number. WHY: every reader finds a role by the unit's own level and number, and a role on a level-3 unit written as level 2 would name another unit. HOW: write a unit scope with the kind by leaf or upper unit and the unit's own level, and the organisation and all units with neither.");
                Assert.That(PermissionScope.FromStored(kind, level, number), Is.EqualTo(read), "WHAT: the same stored row reads as two different scopes. WHY: rows on the same scope must be found the same, so a direct role can replace a group's role on it. HOW: make a scope equal to any scope read from the same kind, level and number.");
                Assert.That(read, Is.Not.InstanceOf<PermissionScope.NamesNothing>(), "WHAT: a well-formed stored row reads as a scope that names nothing. WHY: the role on it would grant nothing. HOW: read System and all units without a number, and a unit kind with its level and number.");
            }
        }

        [TestCase(PermissionScopeType.System, null, 5, TestName = "L7 a stored System row with a number names nothing")]
        [TestCase(PermissionScopeType.Portfolio, null, 5, TestName = "L7 a stored unit row without its level names nothing")]
        [TestCase(PermissionScopeType.Team, 1, null, TestName = "L7 a stored unit row without its number names nothing")]
        public void A_stored_row_that_names_no_scope_reads_as_unreadable(PermissionScopeType kind, int? level, int? number)
        {
            var read = PermissionScope.FromStored(kind, level, number);

            Assert.That(read, Is.InstanceOf<PermissionScope.NamesNothing>(), $"WHAT: the stored row ({kind}, level {level?.ToString() ?? "none"}, number {number?.ToString() ?? "none"}) reads as a scope, {read}. WHY: a numbered System row read as the organisation would make its holder System Admin, and a unit row without level or number could land on another unit. HOW: read such a row as Unreadable, which grants nothing.");
        }
    }
}
