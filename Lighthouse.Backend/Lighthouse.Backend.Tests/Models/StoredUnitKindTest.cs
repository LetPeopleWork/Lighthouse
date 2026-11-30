using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;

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

        // The refusal's own message cannot be built yet: formatting the unit asks for its level role, which an off-level
        // unit does not have, so the unit's refusal surfaces first. Either refusal keeps the unit from reading as a scope.
        [TestCase("System")]
        [TestCase("AllUnits")]
        public void A_unit_on_a_level_named_like_a_non_unit_scope_has_no_stored_scope(string level)
        {
            Assert.That(
                () => StoredUnitKind.PermissionScopeTypeOf(new UnitId(level, 4)),
                Throws.InstanceOf<ArgumentOutOfRangeException>().Or.InstanceOf<InvalidOperationException>(),
                "WHAT: a unit off the Team and Portfolio levels read as a stored scope. WHY: a scope name that is not a level is not a unit. HOW: check the level key before parsing the kind.");
        }
    }
}
