using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Domain;

namespace Lighthouse.Backend.Tests.Modules.Licensing.Domain
{
    [TestFixture]
    public class FreeTierLimitsTest
    {
        [Test]
        public void A_level_role_with_no_limit_is_refused_with_the_roles_that_have_one()
        {
            var unknown = (LevelRole)99;

            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => FreeTierLimits.For(unknown, 3));

            Assert.That(refusal!.Message, Does.StartWith("The level role 99 has no free-tier limit. Ask for Leaf or FeatureLevel."), "WHAT: an unknown level role got a limit or a silent refusal. WHY: only Leaf and FeatureLevel have one. HOW: refuse and name both.");
        }
    }
}
