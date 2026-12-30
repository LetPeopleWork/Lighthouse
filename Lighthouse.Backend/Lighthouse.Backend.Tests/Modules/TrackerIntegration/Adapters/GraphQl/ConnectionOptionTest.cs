using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.GraphQl
{
    [TestFixture]
    public class ConnectionOptionTest
    {
        [TestCase(SecretState.LegacyCbc)]
        [TestCase(SecretState.LegacyPlaintext)]
        public void A_secret_kept_the_way_an_earlier_version_did_can_still_be_used(SecretState kept)
        {
            var option = ConnectionOption.Of(ListedConnectionOption.Of(new WorkTrackingSystemConnectionOption { Key = "ApiKey", Value = "made-up-key", IsSecret = true }, kept));

            Assert.That(option.SecretState, Is.EqualTo(ConnectionSecretState.Stored),
                "WHAT: a secret kept in an older form is not called stored. WHY: the admin would enter a secret again that still works. HOW: call only a secret that cannot be read any more unreadable.");
        }

        [Test]
        public void An_option_without_a_text_is_told_apart_from_a_secret_whose_text_is_held_back()
        {
            var empty = ConnectionOption.Of(ListedConnectionOption.Of(new WorkTrackingSystemConnectionOption { Key = "Timeout", Value = string.Empty }));
            var secret = ConnectionOption.Of(ListedConnectionOption.Of(new WorkTrackingSystemConnectionOption { Key = "ApiKey", Value = "made-up-key", IsSecret = true }, SecretState.Envelope));

            Assert.That((empty.Value, secret.Value), Is.EqualTo((string.Empty, (string?)null)),
                "WHAT: an empty text and a held back secret look alike, or the secret is there. WHY: the form shows the text, and a secret never leaves the server. HOW: give a secret no value at all.");
        }
    }
}
