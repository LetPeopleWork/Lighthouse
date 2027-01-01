namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// A System Admin checks and creates a connection to a git repository that holds cards. The repository is a real one, served
    /// by git itself over HTTP on this machine; everything in Lighthouse is the product's own.
    /// </summary>
    [TestFixture]
    public class AConnectionToACardRepositoryTest : CardRepositoriesAtThePortTest
    {
        private const string Token = "made-up-token-of-the-card-repository";

        [SetUp]
        public Task GivenTheTrackerIsOffered() => GivenLighthouseRuns(withTheTrackerOffered: true);

        [TestCase("trunk", "", "sha1", TestName = "A repository with cards on its default branch can be connected without naming a branch")]
        [TestCase("kanban", "kanban", "sha1", TestName = "A repository with cards on a branch of their own can be connected by naming the branch")]
        [TestCase("trunk", "", "sha256", TestName = "A repository with cards in git's SHA-256 format can be connected")]
        public async Task A_repository_with_cards_can_be_connected(string cardsAreOn, string branchEntered, string format)
        {
            var repository = Repositories.Add("backlog", defaultBranch: "trunk", format);
            repository.Commit("README.md", "Only code here.");
            repository.SwitchTo(cardsAreOn);
            repository.CommitABoardOfFeatures();
            repository.SwitchTo("trunk");

            var verdict = await WhenANewConnectionIsChecked(await TheWayIn(withToken: false), repository.Address, branchEntered);

            Assert.That(verdict.Code, Is.EqualTo("valid"),
                $"WHAT: the check refused a repository that can be read: {verdict.Message}. WHY: an admin can only go on when the check succeeds, and an empty branch means the default one. HOW: read the entered branch, or the default branch when none is entered, in both formats of git, and look for a workflow file.");
        }

        private static IEnumerable<TestCaseData> RepositoriesThatCannotBeUsed()
        {
            yield return new TestCaseData((Func<GitHost, string>)(host => host.AddressOf("nowhere")), "The repository was not found, or the token has no access to it.")
                .SetArgDisplayNames("no such repository");
            yield return new TestCaseData((Func<GitHost, string>)(host => host.AddAWebPage("about-us")), "This address is not a git repository.")
                .SetArgDisplayNames("a web page");
            yield return new TestCaseData((Func<GitHost, string>)(host => host.Add("code").Commit("README.md", "Only code here.").Address), "No workflow file found in this repository.")
                .SetArgDisplayNames("no workflow file");
            yield return new TestCaseData((Func<GitHost, string>)(host => host.AddWithTooManyRequests("busy")), "The server 127.0.0.1 answered with the error 429. Try again later.")
                .SetArgDisplayNames("too many requests");
        }

        [TestCaseSource(nameof(RepositoriesThatCannotBeUsed))]
        public async Task A_repository_that_cannot_be_used_is_refused_with_the_reason_in_plain_words(Func<GitHost, string> addressOn, string reason)
        {
            var verdict = await WhenANewConnectionIsChecked(await TheWayIn(withToken: false), addressOn(Repositories));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict.Code, Is.Not.EqualTo("valid"), "WHAT: the check accepted a repository no card can be read from. WHY: the admin would find out only when a unit stays empty. HOW: refuse it.");
            Assert.That(verdict.Message, Is.EqualTo(reason), "WHAT: the refusal does not say the confirmed sentence. WHY: the admin has to know what to change. HOW: answer the sentence for this reason, never a general or technical one.");
        }

        [Test]
        public async Task A_token_is_not_sent_to_an_address_without_encryption_and_is_repeated_nowhere()
        {
            var repository = Repositories.Add("backlog").CommitABoardOfFeatures();

            var verdict = await WhenANewConnectionIsChecked(await TheWayIn(withToken: true), repository.Address, token: Token);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict.Code, Is.Not.EqualTo("valid"), "WHAT: a token was accepted for an http address. WHY: anyone on the way could read it. HOW: accept a token only together with https.");
            Assert.That(verdict.Message, Is.EqualTo("An access token is only sent over https. Enter an address that starts with https://."), "WHAT: the refusal does not say the confirmed sentence. WHY: the admin has to learn that the address must be https. HOW: answer this sentence, not a general or technical one.");
            Assert.That(Repositories.Requests, Is.Empty, "WHAT: the server received a request. WHY: the token must not leave Lighthouse unencrypted, so nothing may be sent at all. HOW: judge the address before the first request.");
            Assert.That(verdict.WholeAnswer, Does.Not.Contain(Token), "WHAT: the answer repeats the token. WHY: a secret never leaves the server again. HOW: name the address only.");
            Assert.That(EverythingLogged, Has.None.Contains(Token), "WHAT: the log holds the token. WHY: logs are read and shared. HOW: never log what was entered as a secret.");
        }
    }
}
