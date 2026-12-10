using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>When the first System Admin may be claimed. The refusals are shown where the role is claimed.</summary>
    [TestFixture]
    public class BootstrapPolicyTest
    {
        [Test]
        public void The_first_System_Admin_may_be_claimed_while_none_is_stored_and_none_is_configured()
        {
            var bootstrap = new BootstrapPolicy(emergencyAdminIsConfigured: false, systemAdminIsStored: false);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(bootstrap.IsOpen, Is.True, "WHAT: a fresh instance is closed. WHY: someone has to become the first System Admin. HOW: open it while none is stored and none is configured.");
                Assert.That(bootstrap.Claim().Succeeded, Is.True, "WHAT: an open claim was refused. WHY: what is shown as open must be open. HOW: accept the claim whenever it is open.");
            }
        }
    }
}
