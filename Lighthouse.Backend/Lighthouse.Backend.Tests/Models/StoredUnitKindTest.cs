using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Tests.Models
{
    /// <summary>A stored kind is a unit only when it names a level, and a unit has a stored kind only on a level that has one.</summary>
    [TestFixture]
    public class StoredUnitKindTest
    {
        [Test]
        public void A_stored_scope_that_names_no_level_is_refused_as_a_unit()
        {
            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => StoredUnitKind.UnitOf(PermissionScopeType.System, 4));

            Assert.That(refusal!.Message, Does.StartWith("The stored PermissionScopeType 'System' names no level, so it is not a unit. Decide 'System' where it is stored, and ask for a unit only for Team or Portfolio."), "WHAT: the System scope became a unit or was refused without the fix. WHY: only Team and Portfolio name a level. HOW: refuse and name both levels.");
        }

        [TestCase(OwnerType.Team, 1)]
        [TestCase(OwnerType.Portfolio, 2)]
        public void An_owner_kind_is_the_level_of_its_unit(OwnerType kind, int level)
        {
            Assert.That(StoredUnitKind.LevelNumberOf(kind), Is.EqualTo(level));
        }

        [TestCase(PermissionScopeType.System, null)]
        [TestCase(PermissionScopeType.Team, 1)]
        [TestCase(PermissionScopeType.Portfolio, 2)]
        [TestCase(PermissionScopeType.AllUnits, null)]
        public void A_permission_scope_has_a_level_only_when_it_names_a_unit_level(PermissionScopeType kind, int? level)
        {
            Assert.That(StoredUnitKind.LevelNumberOf(kind), Is.EqualTo(level));
        }

        [TestCase(RefreshType.Team, 1)]
        [TestCase(RefreshType.Portfolio, 2)]
        [TestCase(RefreshType.Forecast, 2)]
        public void A_refresh_concerns_the_level_of_the_unit_it_runs_for(RefreshType kind, int level)
        {
            Assert.That(StoredUnitKind.LevelNumberOf(kind), Is.EqualTo(level));
        }

        [Test]
        public void A_unit_on_the_Team_or_Portfolio_level_is_stored_as_that_kind()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StoredUnitKind.OwnerTypeOf(UnitId.ForTeam(4)), Is.EqualTo(OwnerType.Team));
                Assert.That(StoredUnitKind.ReportOwnerKindOf(UnitId.ForTeam(4)), Is.EqualTo(ReportOwnerKind.Team));
                Assert.That(StoredUnitKind.ReportOwnerKindOf(UnitId.ForPortfolio(4)), Is.EqualTo(ReportOwnerKind.Portfolio));
                Assert.That(StoredUnitKind.PermissionScopeTypeOf(UnitId.ForPortfolio(4)), Is.EqualTo(PermissionScopeType.Portfolio));
            }
        }

        [Test]
        public void A_Team_and_a_Portfolio_sit_on_the_level_of_their_kind()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(new Team().LevelId, Is.EqualTo(1));
                Assert.That(new Portfolio().LevelId, Is.EqualTo(2));
            }
        }

        [TestCase(3)]
        [TestCase(99)]
        public void A_unit_on_any_upper_level_is_stored_with_the_upper_unit_scope(int level)
        {
            Assert.That(
                StoredUnitKind.PermissionScopeTypeOf(new UnitId(new LevelId(level), 4)),
                Is.EqualTo(PermissionScopeType.Portfolio),
                "WHAT: a unit above level 2 is not stored with the upper unit's scope kind. WHY: the kind says leaf or upper unit, and the row's own level says which upper level. HOW: answer the scope kind by leaf or upper unit.");
        }
    }
}
