using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>Who may stop being a System Admin, with none stored. One or more stored is shown where people are removed.</summary>
    [TestFixture]
    public class LastSystemAdminPolicyTest
    {
        [Test]
        public void Anyone_may_go_while_no_System_Admin_is_stored()
        {
            var removing = new LastSystemAdminPolicy([]).Removing(42);

            Assert.That(removing.Succeeded, Is.True,
                "WHAT: someone was kept as the last System Admin although none is stored. WHY: only a person who holds the role can be the last to hold it. HOW: refuse only when this person is the one holding it.");
        }
    }
}
