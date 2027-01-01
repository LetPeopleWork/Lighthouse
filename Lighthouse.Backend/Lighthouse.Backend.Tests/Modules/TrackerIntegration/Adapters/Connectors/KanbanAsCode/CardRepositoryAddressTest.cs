using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    [TestFixture]
    public class CardRepositoryAddressTest
    {
        private const string Token = "a-secret-of-alex";

        private const string NoWebAddress = "Enter the address of the repository as a web address that starts with https://.";

        private const string SignInInTheAddress = "Enter the address without a user name or password. An access token has a field of its own.";

        [TestCase("https://git.example.test/acme/cards.git", Token, "https://git.example.test/acme/cards.git")]
        [TestCase("  https://git.example.test/acme/cards/ ", null, "https://git.example.test/acme/cards")]
        [TestCase("http://git.example.test:3000/acme/cards", null, "http://git.example.test:3000/acme/cards")]
        [TestCase("http://git.example.test/acme/cards", "  ", "http://git.example.test/acme/cards")]
        public void AWebAddress_IsAccepted(string entered, string? token, string address)
        {
            Assert.That(CardRepositoryAddress.From(entered, token).ToString(), Is.EqualTo(address));
        }

        [TestCase("https://git.example.test/acme/cards", Token, true)]
        [TestCase("https://git.example.test/acme/cards/", Token, true)]
        [TestCase("https://git.example.test/acme/other", Token, false)]
        [TestCase("https://git.example.test/acme/cards", "another-token", false)]
        [TestCase("https://git.example.test/acme/cards", null, false)]
        public void TwoAreEqual_OnlyWithTheSameAddressAndTheSameToken(string entered, string? token, bool areEqual)
        {
            Assert.That(CardRepositoryAddress.From(entered, token).Equals(CardRepositoryAddress.From("https://git.example.test/acme/cards", Token)), Is.EqualTo(areEqual));
        }

        [Test]
        public void ABlankToken_IsNotSent()
        {
            using var request = CardRepositoryAddress.From("https://git.example.test/acme/cards", "  ").RequestTo("/info/refs", content: null);

            Assert.That(request.Headers.Authorization, Is.Null);
        }

        [TestCase("", null, NoWebAddress)]
        [TestCase("git@git.example.test:acme/cards.git", null, NoWebAddress)]
        [TestCase("ssh://git.example.test/acme/cards.git", null, NoWebAddress)]
        [TestCase("git://git.example.test/acme/cards.git", null, NoWebAddress)]
        [TestCase("file:///srv/cards.git", null, NoWebAddress)]
        [TestCase("/srv/cards.git", null, NoWebAddress)]
        [TestCase("https://alex:" + Token + "@git.example.test/acme/cards", null, SignInInTheAddress)]
        [TestCase("https://" + Token + "@git.example.test/acme/cards", null, SignInInTheAddress)]
        [TestCase("https://git.example.test/acme/cards?private_token=" + Token, null, "Enter the address of the repository without the part that starts with ? or #.")]
        [TestCase("https://git.example.test/acme/cards#" + Token, null, "Enter the address of the repository without the part that starts with ? or #.")]
        [TestCase("http://git.example.test/acme/cards", Token, "An access token is only sent over https. Enter an address that starts with https://.")]
        public void AnythingElse_IsRefusedWithoutRepeatingIt(string entered, string? token, string message)
        {
            Assert.That(() => CardRepositoryAddress.From(entered, token), Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(message));
        }
    }
}
