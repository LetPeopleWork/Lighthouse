using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.SecretOnAddressChange
{
    /// <summary>
    /// A tracker secret belongs to the address it was entered for. Saving or checking a connection at another address
    /// needs the secret again; an edit that keeps the address does not. Driven on a real database with the product's
    /// own encryption, against trackers that remember what they were sent.
    /// </summary>
    [TestFixture]
    public class ChangedAddressNeedsTheSecretTest
    {
        private const string FormerAddress = "https://payments.atlassian.net";

        private const string NewAddress = "https://billing.atlassian.net";

        private const string FormerToken = "token-for-payments";

        private const string NewToken = "token-for-billing";

        private const string StoredClientSecret = "client-secret-of-the-app";

        private const string NewName = "Payments (renamed)";

        private const int NotStoredYet = 0;

        private static readonly EncryptionKey KeyOfThisInstallation = new("key-this-installation", Convert.FromBase64String("2gMy+eBfMpbvIUlN9fyFHwpBNlNBpw+SVuAOmMVXsaE="));

        private static readonly EncryptionKey KeyThatIsGone = new("key-that-is-gone", Convert.FromBase64String("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8="));

        private static readonly CryptoService Crypto = CryptoWith(KeyOfThisInstallation);

        private static readonly string[] AddressOptions = [JiraWorkTrackingOptionNames.Url, AzureDevOpsWorkTrackingOptionNames.Url, ServiceNowWorkTrackingOptionNames.InstanceUrl];

        private readonly List<SentToATracker> sent = [];

        private ServicePortHarness harness = null!;

        public enum TheChange
        {
            AnotherAddress,
            NoAddressAtAll,
            AnotherTracker,
            AnotherAddressWithTheStoredEncryptedSecretSentBack,
            AnotherAddressWithOnlyTheClientSecretTyped,
        }

        [SetUp]
        public void GiveTheScenarioItsOwnDatabaseAndTrackers()
        {
            sent.Clear();
            harness = UnitPorts.NewHarness(RegisterTheConnectionPorts);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase(TheChange.AnotherAddress)]
        [TestCase(TheChange.NoAddressAtAll)]
        [TestCase(TheChange.AnotherTracker)]
        [TestCase(TheChange.AnotherAddressWithOnlyTheClientSecretTyped)]
        public async Task A_save_that_changes_the_address_without_its_secret_is_refused_and_stores_nothing(TheChange change)
        {
            var connectionId = await GivenAJiraConnection();
            var before = await Stored(connectionId);
            ConnectionSaveOutcome? outcome = null;

            var writes = await harness.Writes.DuringAsync(async () => outcome = await Save(connectionId, connection =>
            {
                connection.Name = NewName;
                Make(change, connection);
            }));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome!.Refused, Is.True, "WHAT: the save was accepted. WHY: the stored secret was entered for the former address and must not follow the connection to another one. HOW: refuse a changed address unless every secret sent to it came with it.");
            Assert.That(outcome.FieldsInUse, Is.Empty, "WHAT: the refusal names fields in use. WHY: this save is refused for its address. HOW: tell the two refusals apart.");
            Assert.That(await Stored(connectionId), Is.EqualTo(before), "WHAT: the refused save changed the stored connection. WHY: a refused save changes neither name, address, secret nor version. HOW: judge before storing.");
            Assert.That(writes.StatementsThatWrote, Is.Empty, "WHAT: the refused save wrote to the database. WHY: it stores nothing. HOW: judge before the first write.");
        }

        [Test]
        public async Task A_save_that_changes_the_address_with_its_secret_is_stored_and_the_new_address_receives_only_that_secret()
        {
            var connectionId = await GivenAJiraConnection();

            var outcome = await Save(connectionId, connection =>
            {
                Set(connection, JiraWorkTrackingOptionNames.Url, NewAddress);
                Set(connection, JiraWorkTrackingOptionNames.ApiToken, NewToken);
            });
            var stored = await Stored(connectionId);
            await Check(AJiraConnection(connectionId, NewAddress, token: string.Empty));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.Refused, Is.False, "WHAT: a save with the new address and its secret was refused. WHY: this is how an admin moves a connection. HOW: accept it once the secret came with it.");
            Assert.That(stored.Options, Is.EqualTo(OptionsOfAJiraConnection(NewAddress, NewToken)), "WHAT: the address and its secret were not stored, or the client secret was lost. WHY: the client secret never goes to the tracker's address, so it stays. HOW: store what was sent and forget only the tracker's own secrets.");
            Assert.That(sent, Is.EqualTo(new[] { new SentToATracker(connectionId, NewAddress, NewToken) }), "WHAT: the new address received something else. WHY: it may only receive the secret entered for it. HOW: use the stored secret only at the stored address.");
        }

        private static IEnumerable<TestCaseData> ConnectionsThatKeepTheirAddress()
        {
            yield return Kept(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud, JiraWorkTrackingOptionNames.Url, FormerAddress, JiraWorkTrackingOptionNames.ApiToken, "a Jira Cloud connection");
            yield return Kept(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraDataCenter, JiraWorkTrackingOptionNames.Url, "https://jira.example.org/tracker", JiraWorkTrackingOptionNames.ApiToken, "a Jira Data Center connection");
            yield return Kept(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraScopedToken, JiraWorkTrackingOptionNames.Url, FormerAddress, JiraWorkTrackingOptionNames.ApiToken, "a Jira connection with a scoped token");
            yield return Kept(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraOAuth, JiraWorkTrackingOptionNames.Url, FormerAddress, OAuthWorkTrackingOptionNames.ClientSecret, "a Jira connection that signs in");
            yield return Kept(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsPat, AzureDevOpsWorkTrackingOptionNames.Url, "https://dev.azure.com/payments", AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken, "an Azure DevOps connection with a token");
            yield return Kept(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsOAuth, AzureDevOpsWorkTrackingOptionNames.Url, "https://dev.azure.com/payments", OAuthWorkTrackingOptionNames.ClientSecret, "an Azure DevOps connection that signs in");
            yield return Kept(WorkTrackingSystems.ServiceNow, AuthenticationMethodKeys.ServiceNowBasic, ServiceNowWorkTrackingOptionNames.InstanceUrl, "https://payments.service-now.com", ServiceNowWorkTrackingOptionNames.Password, "a ServiceNow connection");
            yield return Kept(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud, JiraWorkTrackingOptionNames.Url, $"{FormerAddress}/jira/", JiraWorkTrackingOptionNames.ApiToken, "a Jira connection whose stored address is still a page of the site");
        }

        [TestCaseSource(nameof(ConnectionsThatKeepTheirAddress))]
        public async Task A_new_name_is_saved_without_the_secret(WorkTrackingSystems tracker, string method, string addressOption, string address, string secretOption)
        {
            var connectionId = await GivenAConnection(tracker, method, (addressOption, address, false), (secretOption, FormerToken, true));

            // The route hands over a Jira address cut back to its site, whatever form is stored.
            var outcome = await Save(connectionId, connection =>
            {
                connection.Name = NewName;
                Set(connection, addressOption, address.Replace("/jira/", string.Empty, StringComparison.Ordinal));
            });
            var stored = await Stored(connectionId);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.Refused, Is.False, "WHAT: a new name was refused. WHY: the address stays, so nothing has to be entered again. HOW: ask for the secret only when the address differs.");
            Assert.That(stored.Name, Is.EqualTo(NewName), "WHAT: the new name was not stored. WHY: that is the save. HOW: store it.");
            Assert.That(stored.Options, Does.Contain($"{secretOption}={FormerToken}"), "WHAT: the secret was lost. WHY: it still belongs to its address. HOW: leave it as stored when the address stays.");
        }

        [TestCase(NewAddress, TestName = "A token left out while one save changes the sign-in method and the address is gone when the method is switched back")]
        [TestCase(FormerAddress, TestName = "A token left out while one save changes the sign-in method and a later one the address is gone when the method is switched back")]
        public async Task A_token_left_out_while_the_address_and_the_sign_in_method_change_is_not_there_when_the_method_is_switched_back(string addressSavedWithTheSwitch)
        {
            var connectionId = await GivenAJiraConnection();

            var switched = await Save(connectionId, connection =>
            {
                connection.AuthenticationMethodKey = AuthenticationMethodKeys.JiraOAuth;
                Set(connection, JiraWorkTrackingOptionNames.Url, addressSavedWithTheSwitch);
            });
            var moved = await Save(connectionId, connection => Set(connection, JiraWorkTrackingOptionNames.Url, NewAddress));
            await Save(connectionId, connection => connection.AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud);
            await Check(AJiraConnection(connectionId, NewAddress, token: string.Empty));

            using var _ = Assert.EnterMultipleScope();
            Assert.That((switched.Refused, moved.Refused), Is.EqualTo((false, false)), "WHAT: the switch to signing in, or the new address after it, was refused. WHY: there is no secret to type for a sign-in. HOW: accept it.");
            Assert.That((await Stored(connectionId)).Options, Does.Not.Contain($"{JiraWorkTrackingOptionNames.ApiToken}={FormerToken}"), "WHAT: the token of the former address is still stored. WHY: switching back would use it at the new address. HOW: forget every secret of the tracker that was not entered with a changed address, whichever method uses it.");
            Assert.That(sent.Select(each => each.Secrets), Has.None.Contains(FormerToken), "WHAT: the new address received the token of the former one. WHY: a secret stays with its address. HOW: do not keep it when the address changes.");
        }

        [Test]
        public async Task Of_two_saves_opened_together_without_a_version_the_later_one_is_refused_and_the_address_keeps_its_own_secret()
        {
            var connectionId = await GivenAJiraConnection();
            using var firstPerson = harness.NewScope();
            using var secondPerson = harness.NewScope();
            var first = await Open(firstPerson, connectionId);
            var second = await Open(secondPerson, connectionId);
            Set(first.Connection, JiraWorkTrackingOptionNames.Url, NewAddress);
            Set(first.Connection, JiraWorkTrackingOptionNames.ApiToken, NewToken);
            Set(second.Connection, JiraWorkTrackingOptionNames.ApiToken, "renewed-token-for-payments");
            await Commit(firstPerson, first);

            await Assert.ThatAsync(
                () => Commit(secondPerson, second),
                Throws.TypeOf<DbUpdateConcurrencyException>(),
                "WHAT: the later save was stored although the connection changed after it was opened. WHY: its secret was typed for the former address and would sit beside the new one. HOW: without a version from the caller, compare the one read when the save was opened.");

            Assert.That((await Stored(connectionId)).Options, Is.EqualTo(OptionsOfAJiraConnection(NewAddress, NewToken)), "WHAT: the stored address and secret are not the pair the first person saved. WHY: a refused save changes nothing. HOW: write nothing.");
        }

        private static IEnumerable<TestCaseData> ChecksWithoutTheSecret()
        {
            yield return Refused(TheChange.AnotherAddress, JiraWorkTrackingOptionNames.ApiToken, "The address changed. Enter the API Token again.", "another address");
            yield return Refused(TheChange.NoAddressAtAll, JiraWorkTrackingOptionNames.ApiToken, "The address changed. Enter the API Token again.", "a connection sent without its address");
            yield return Refused(TheChange.AnotherTracker, AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken, "The address changed. Enter the Personal Access Token again.", "another tracker at the same address");
            yield return Refused(TheChange.AnotherAddressWithTheStoredEncryptedSecretSentBack, JiraWorkTrackingOptionNames.ApiToken, "The address changed. Enter the API Token again.", "another address with the encrypted secret sent back as it is stored");
        }

        [TestCaseSource(nameof(ChecksWithoutTheSecret))]
        public async Task A_check_at_a_changed_address_without_the_secret_is_refused(TheChange change, string field, string text)
        {
            var connectionId = await GivenAJiraConnection();
            var proposed = AJiraConnection(connectionId, FormerAddress, token: string.Empty);
            if (change == TheChange.AnotherAddressWithTheStoredEncryptedSecretSentBack)
            {
                Set(proposed, JiraWorkTrackingOptionNames.ApiToken, await AsStored(connectionId, JiraWorkTrackingOptionNames.ApiToken));
            }

            Make(change, proposed);

            var answer = await Check(proposed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(sent, Is.Empty, "WHAT: the changed address received a request. WHY: nothing may leave Lighthouse before the secret was entered again. HOW: judge the address before asking the tracker.");
            Assert.That((answer.IsValid, answer.Code), Is.EqualTo((false, "secret_required")), "WHAT: the check answered otherwise. WHY: the page tells this refusal by its code. HOW: answer secret_required.");
            Assert.That(answer.Message, Is.EqualTo(text), "WHAT: the text differs. WHY: the admin looks for the field by the name the page shows. HOW: name the missing secret as the sign-in method that was sent displays it.");
            Assert.That(answer.FieldName, Is.EqualTo(field), "WHAT: another field is named. WHY: the page points at the field to fill. HOW: name the first missing secret of the sign-in method that was sent.");
        }

        // Jira Data Center keeps its token under the same option as Jira Cloud and shows it under another name.
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraDataCenter, "Jira Url", "Api Token", "The address changed. Enter the Personal Access Token again.", TestName = "Checking another address of a Jira Data Center connection is refused with \"The address changed. Enter the Personal Access Token again.\"")]
        [TestCase(WorkTrackingSystems.ServiceNow, AuthenticationMethodKeys.ServiceNowBasic, ServiceNowWorkTrackingOptionNames.InstanceUrl, ServiceNowWorkTrackingOptionNames.Password, "The address changed. Enter the Password again.", TestName = "Checking another address of a ServiceNow connection is refused with \"The address changed. Enter the Password again.\"")]
        public async Task A_check_at_a_changed_address_names_the_missing_secret_as_the_page_shows_it(WorkTrackingSystems tracker, string method, string addressOption, string secretOption, string text)
        {
            var connectionId = await GivenAConnection(tracker, method, (addressOption, "https://former.example.org", false), (secretOption, FormerToken, true));
            var proposed = AConnection(tracker, method, (addressOption, "https://new.example.org", false), (secretOption, string.Empty, true));
            proposed.Id = connectionId;

            var answer = await Check(proposed);

            Assert.That(answer.Message, Is.EqualTo(text), "WHAT: the text differs. WHY: the admin looks for the field by the name the page shows. HOW: name the missing secret as the sign-in method of the connection displays it, not by the name it is stored under.");
        }

        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraOAuth, "jira.no-longer-known.oauth", "Jira Url", "The address changed. Enter the API Token again.", TestName = "The sign-in of a Jira connection stays with its address when the check names a method Jira does not have, and the check says \"The address changed. Enter the API Token again.\"")]
        [TestCase(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsOAuth, "ado.no-longer-known.oauth", "Azure DevOps Url", "The address changed. Enter the Personal Access Token again.", TestName = "The sign-in of an Azure DevOps connection stays with its address when the check names a method Azure DevOps does not have, and the check says \"The address changed. Enter the Personal Access Token again.\"")]
        public async Task The_sign_in_of_a_connection_stays_with_its_address_when_the_check_names_a_method_the_tracker_does_not_have(WorkTrackingSystems tracker, string storedMethod, string sentMethod, string addressOption, string text)
        {
            var connectionId = await GivenAConnection(tracker, storedMethod, (addressOption, "https://former.example.org", false), (OAuthWorkTrackingOptionNames.ClientSecret, StoredClientSecret, true));
            var proposed = AConnection(tracker, sentMethod, (addressOption, "https://new.example.org", false));
            proposed.Id = connectionId;

            var answer = await Check(proposed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(sent, Is.Empty, "WHAT: the check went on to the tracker, which reads and renews the stored sign-in. WHY: a sign-in belongs to its address. HOW: refuse a changed address with a method the tracker does not have before asking the tracker.");
            Assert.That((answer.IsValid, answer.Code, answer.Message), Is.EqualTo((false, "secret_required", text)), "WHAT: the check answered otherwise. WHY: the admin must learn what to do. HOW: ask for the secret of the tracker's first method that needs one, as the page shows it.");
        }

        // ServiceNow has one way to sign in, so it accepts the typed password whatever sign-in method is sent along.
        [TestCase(AuthenticationMethodKeys.JiraCloud, WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud, "Jira Url", "Api Token", TestName = "A check at another address hands the tracker what was typed and nothing of the stored connection")]
        [TestCase(AuthenticationMethodKeys.JiraOAuth, WorkTrackingSystems.ServiceNow, AuthenticationMethodKeys.JiraOAuth, ServiceNowWorkTrackingOptionNames.InstanceUrl, ServiceNowWorkTrackingOptionNames.Password, TestName = "A check as another tracker hands it what was typed and nothing of the stored sign-in")]
        public async Task A_check_at_a_changed_address_with_the_secret_typed_sends_only_that_secret_there(string storedMethod, WorkTrackingSystems tracker, string method, string addressOption, string secretOption)
        {
            var connectionId = await GivenAConnection(
                WorkTrackingSystems.Jira,
                storedMethod,
                (JiraWorkTrackingOptionNames.Url, FormerAddress, false),
                (JiraWorkTrackingOptionNames.ApiToken, FormerToken, true),
                (OAuthWorkTrackingOptionNames.ClientSecret, StoredClientSecret, true));
            var proposed = AConnection(tracker, method, (addressOption, NewAddress, false), (secretOption, NewToken, true), (OAuthWorkTrackingOptionNames.ClientSecret, string.Empty, true));
            proposed.Id = connectionId;

            var answer = await Check(proposed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.IsValid, Is.True, "WHAT: the check was refused. WHY: the secret came with the address. HOW: ask the tracker.");
            Assert.That(sent, Is.EqualTo(new[] { new SentToATracker(NotStoredYet, NewAddress, NewToken) }), "WHAT: the tracker was handed something of the stored connection. WHY: a changed address may only receive what was typed for it, and the stored sign-in is found through the connection's id. HOW: check the proposal as a new connection, without the stored id and without any stored secret.");
        }

        [Test]
        public async Task A_check_that_keeps_the_address_uses_the_stored_secret()
        {
            var connectionId = await GivenAJiraConnection();

            var answer = await Check(AJiraConnection(connectionId, FormerAddress, token: string.Empty));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.IsValid, Is.True, "WHAT: the check was refused. WHY: nothing about the address changed. HOW: use the stored secret.");
            Assert.That(sent, Is.EqualTo(new[] { new SentToATracker(connectionId, FormerAddress, FormerToken) }), "WHAT: the tracker was not asked with what is stored. WHY: a check without retyping must test the stored secret or the stored sign-in, which is found through the connection's id. HOW: keep the id and fill the stored secret in while the address stays.");
        }

        [Test]
        public async Task A_connection_being_created_is_checked_with_what_was_typed()
        {
            var answer = await Check(AJiraConnection(connectionId: 0, NewAddress, NewToken));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.IsValid, Is.True, "WHAT: a new connection was refused. WHY: there is no former address to compare with. HOW: judge only a stored connection.");
            Assert.That(sent, Is.EqualTo(new[] { new SentToATracker(NotStoredYet, NewAddress, NewToken) }), "WHAT: the tracker received something else. WHY: the check must test what was typed. HOW: pass it on.");
        }

        [TestCase(TestName = "A stored secret that is lost is never sent and the check says \"The stored Api Token cannot be read with the current encryption key. Enter it again to store it under the key this instance uses now.\"")]
        public async Task A_stored_secret_that_cannot_be_read_any_more_is_named_and_never_sent_when_the_address_stays()
        {
            var lostSecret = CryptoWith(KeyThatIsGone).Encrypt(FormerToken);
            var connectionId = await GivenAConnection(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud, (JiraWorkTrackingOptionNames.Url, FormerAddress, false), (JiraWorkTrackingOptionNames.ApiToken, lostSecret, true));

            var answer = await Check(AJiraConnection(connectionId, FormerAddress, token: string.Empty));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(sent, Is.Empty, "WHAT: a secret nobody can read was sent. WHY: the tracker would call it expired and the admin would renew the wrong thing. HOW: check that it can be read first.");
            Assert.That((answer.IsValid, answer.Code, answer.FieldName), Is.EqualTo((false, "secret_cannot_be_read", JiraWorkTrackingOptionNames.ApiToken)), "WHAT: the check answered otherwise. WHY: the admin must know which secret was lost. HOW: name it under its own code.");
            Assert.That(answer.Message, Is.EqualTo("The stored Api Token cannot be read with the current encryption key. Enter it again to store it under the key this instance uses now."), "WHAT: the text differs. WHY: it says what to do and carries no part of the stored value or its key. HOW: answer the agreed text.");
            Assert.That(answer.TechnicalDetails, Is.Null, "WHAT: the answer carries more than the text. WHY: details could carry the stored value. HOW: add none.");
        }

        private static TestCaseData Kept(WorkTrackingSystems tracker, string method, string addressOption, string address, string secretOption, string connection)
            => new TestCaseData(tracker, method, addressOption, address, secretOption).SetName($"A new name for {connection} is saved without the secret");

        private static TestCaseData Refused(TheChange change, string field, string text, string proposal)
            => new TestCaseData(change, field, text).SetName($"Checking {proposal} is refused with \"{text}\"");

        private static void Make(TheChange change, WorkTrackingSystemConnection connection)
        {
            switch (change)
            {
                case TheChange.NoAddressAtAll:
                    connection.Options.RemoveAll(option => option.Key == JiraWorkTrackingOptionNames.Url);
                    break;
                case TheChange.AnotherTracker:
                    connection.WorkTrackingSystem = WorkTrackingSystems.AzureDevOps;
                    connection.AuthenticationMethodKey = AuthenticationMethodKeys.AzureDevOpsPat;
                    connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = AzureDevOpsWorkTrackingOptionNames.Url, Value = FormerAddress });
                    break;
                case TheChange.AnotherAddressWithOnlyTheClientSecretTyped:
                    Set(connection, JiraWorkTrackingOptionNames.Url, NewAddress);
                    Set(connection, OAuthWorkTrackingOptionNames.ClientSecret, "another-client-secret");
                    break;
                default:
                    Set(connection, JiraWorkTrackingOptionNames.Url, NewAddress);
                    break;
            }
        }

        private static void Set(WorkTrackingSystemConnection connection, string option, string value)
            => connection.Options.Single(candidate => candidate.Key == option).Value = value;

        private static WorkTrackingSystemConnection AJiraConnection(int connectionId, string address, string token)
        {
            var connection = AConnection(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud, (JiraWorkTrackingOptionNames.Url, address, false), (JiraWorkTrackingOptionNames.ApiToken, token, true));
            connection.Id = connectionId;
            return connection;
        }

        private static string OptionsOfAJiraConnection(string address, string token)
            => $"{JiraWorkTrackingOptionNames.ApiToken}={token}; {JiraWorkTrackingOptionNames.Url}={address}; {OAuthWorkTrackingOptionNames.ClientSecret}={StoredClientSecret}";

        private static WorkTrackingSystemConnection AConnection(WorkTrackingSystems tracker, string method, params (string Key, string Value, bool IsSecret)[] options)
        {
            var connection = new WorkTrackingSystemConnection { Name = "Payments", WorkTrackingSystem = tracker, AuthenticationMethodKey = method };
            connection.Options.AddRange(options.Select(option => new WorkTrackingSystemConnectionOption { Key = option.Key, Value = option.Value, IsSecret = option.IsSecret }));
            return connection;
        }

        private static CryptoService CryptoWith(EncryptionKey key)
            => new(new EncryptionKeyRingHolder(new EncryptionKeyRing(key)), NullLogger<CryptoService>.Instance);

        private static async Task<ConnectionSaveHandle> Open(IServiceScope scope, int connectionId)
            => (await scope.ServiceProvider.GetRequiredService<IConnectionSaveService>().Open(connectionId, CancellationToken.None))!;

        private static Task<ConnectionSaveOutcome> Commit(IServiceScope scope, ConnectionSaveHandle save)
            => scope.ServiceProvider.GetRequiredService<IConnectionSaveService>().Commit(save, concurrencyToken: null, startUpdates: false, CancellationToken.None);

        private Task<int> GivenAJiraConnection()
            => GivenAConnection(
                WorkTrackingSystems.Jira,
                AuthenticationMethodKeys.JiraCloud,
                (JiraWorkTrackingOptionNames.Url, FormerAddress, false),
                (JiraWorkTrackingOptionNames.ApiToken, FormerToken, true),
                (OAuthWorkTrackingOptionNames.ClientSecret, StoredClientSecret, true));

        private async Task<int> GivenAConnection(WorkTrackingSystems tracker, string method, params (string Key, string Value, bool IsSecret)[] options)
        {
            var connection = AConnection(tracker, method, options);
            await UnitPorts.Stored(harness, context => context.WorkTrackingSystemConnections.Add(connection));
            return connection.Id;
        }

        private async Task<ConnectionSaveOutcome> Save(int connectionId, Action<WorkTrackingSystemConnection> edit)
        {
            using var scope = harness.NewScope();
            var save = await Open(scope, connectionId);
            edit(save.Connection);

            return await Commit(scope, save);
        }

        private async Task<ConnectionValidationResult> Check(WorkTrackingSystemConnection proposed)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionValidationService>().Validate(proposed);
        }

        private async Task<StoredConnection> Stored(int connectionId)
        {
            var connection = await Read(connectionId);
            var options = connection.Options.OrderBy(option => option.Key, StringComparer.Ordinal).Select(option => $"{option.Key}={(option.IsSecret ? Crypto.Read(option.Value).PlainText : option.Value)}");
            return new StoredConnection(connection.Name, connection.WorkTrackingSystem, connection.AuthenticationMethodKey, string.Join("; ", options), connection.ConcurrencyToken);
        }

        private async Task<string> AsStored(int connectionId, string option)
            => (await Read(connectionId)).Options.Single(candidate => candidate.Key == option).Value;

        private async Task<WorkTrackingSystemConnection> Read(int connectionId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(connection => connection.Options)
                .SingleAsync(connection => connection.Id == connectionId);
        }

        private void RegisterTheConnectionPorts(IServiceCollection services)
        {
            services.AddSingleton<ICryptoService>(Crypto);
            services.AddSingleton(new Mock<IDomainEventDispatcher>().Object);
            services.AddSingleton(new Mock<ITerminologyService>().Object);
            services.AddSingleton(TrackersThatRememberWhatTheyWereSent());
            services.AddScoped<DefaultsNamingFields>();
            services.AddScoped<IConnectionCredentials, ConnectionCredentials>();
            services.AddScoped<IConnectionCheck, ConnectionCheck>();
            services.AddScoped<IConnectionSaveService, ConnectionSaveService>();
            services.AddScoped<IConnectionValidationService, ConnectionValidationService>();
        }

        private IWorkTrackingConnectorFactory TrackersThatRememberWhatTheyWereSent()
        {
            var connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(tracker => tracker.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            connector.Setup(tracker => tracker.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .Callback<WorkTrackingSystemConnection>(connection => sent.Add(new SentToATracker(connection.Id, AddressOf(connection), SecretsOf(connection))))
                .ReturnsAsync(ConnectionValidationResult.Success());

            return Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector.Object);
        }

        private static string AddressOf(WorkTrackingSystemConnection connection)
            => connection.Options.LastOrDefault(option => AddressOptions.Contains(option.Key))?.Value ?? string.Empty;

        private static string SecretsOf(WorkTrackingSystemConnection connection)
            => string.Join(", ", connection.Options.Where(option => option.IsSecret && !string.IsNullOrEmpty(option.Value)).Select(option => Crypto.Read(option.Value).PlainText));

        private sealed record SentToATracker(int ConnectionId, string Address, string Secrets);

        private sealed record StoredConnection(string Name, WorkTrackingSystems Tracker, string SignInMethod, string Options, Guid Version);
    }
}
