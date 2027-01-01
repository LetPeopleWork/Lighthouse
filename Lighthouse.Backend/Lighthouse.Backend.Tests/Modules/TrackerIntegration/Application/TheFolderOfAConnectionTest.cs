using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application
{
    [TestFixture]
    public class TheFolderOfAConnectionTest
    {
        /// <summary>A secret is never sent back to the form, so an edited connection would show no folder.</summary>
        [Test]
        public void TheFolder_IsNoSecret()
        {
            var method = AuthenticationMethodSchema.GetMethodByKey(WorkTrackingSystems.KanbanAsCode, AuthenticationMethodKeys.KanbanAsCodeFolder);

            Assert.That(method?.Options.Select(option => (option.Key, option.IsSecret)), Is.EqualTo([(CardRepositoryOptionNames.Folder, false)]));
        }
    }
}
