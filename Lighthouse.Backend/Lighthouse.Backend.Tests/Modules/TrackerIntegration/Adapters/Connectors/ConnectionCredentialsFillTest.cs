using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Platform.Encryption;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors
{
    [TestFixture]
    public class ConnectionCredentialsFillTest
    {
        [TestCase("Username", false, "", TestName = "A plain option sent empty stays empty")]
        [TestCase("Api Token", true, "typed", TestName = "A typed secret is kept")]
        public void Fill_takes_only_a_secret_that_was_sent_empty_from_the_stored_connection(string key, bool isSecret, string sent)
        {
            var proposed = AConnectionWith(key, isSecret, sent);

            new ConnectionCredentials(Mock.Of<ICryptoService>()).Fill(AConnectionWith(key, isSecret, "stored"), proposed);

            Assert.That(proposed.Options.Single().Value, Is.EqualTo(sent));
        }

        private static WorkTrackingSystemConnection AConnectionWith(string key, bool isSecret, string value)
        {
            var connection = new WorkTrackingSystemConnection { Name = "Payments", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = key, Value = value, IsSecret = isSecret });
            return connection;
        }
    }
}
