using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors
{
    /// <summary>
    /// When a stored connection's credentials still fit a proposed one: which addresses count as the same, which secret
    /// each sign-in method needs again at another address, and what counts as entering it.
    /// </summary>
    [TestFixture]
    public class ConnectionCredentialsTest
    {
        private const string Cloud = "https://acme.atlassian.net";

        private const string DataCenter = "https://jira.example.org/tracker";

        private const string Organisation = "https://dev.azure.com/acme";

        private const string StoredEncryptedToken = "the-stored-encrypted-token";

        private const string Kept = "the address is kept";

        private const string Entered = "everything was entered again";

        private const string SignIn = "a new sign-in is needed";

        private static readonly string JiraUrl = JiraWorkTrackingOptionNames.Url;

        private static readonly string ApiToken = JiraWorkTrackingOptionNames.ApiToken;

        private static readonly string AzureUrl = AzureDevOpsWorkTrackingOptionNames.Url;

        private static readonly string AccessToken = AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken;

        private static IEnumerable<TestCaseData> AddressPairs()
        {
            yield return Same("the same Jira address", Jira((JiraUrl, Cloud)), Jira((JiraUrl, Cloud)));
            yield return Same("a Jira Cloud address with a slash at the end", Jira((JiraUrl, Cloud)), Jira((JiraUrl, $"{Cloud}/")));
            yield return Same("a page of the same Jira Cloud site", Jira((JiraUrl, Cloud)), Jira((JiraUrl, $"{Cloud}/jira/software/projects/PAY")));
            yield return Same("the site of a Jira address stored as a page", Jira((JiraUrl, $"{Cloud}/jira/")), Jira((JiraUrl, Cloud)));
            yield return Same("a Jira Data Center address with a slash at the end", Jira((JiraUrl, DataCenter)), Jira((JiraUrl, $"{DataCenter}/")));
            yield return Same("a Jira address with a space around it", Jira((JiraUrl, Cloud)), Jira((JiraUrl, $" {Cloud} ")));
            yield return Same("the same Azure DevOps address", AzureDevOps((AzureUrl, Organisation)), AzureDevOps((AzureUrl, Organisation)));
            yield return Same("no address where none is stored", Jira(), Jira());
            yield return Same("Linear, which has no address to change", OnTracker(WorkTrackingSystems.Linear, AuthenticationMethodKeys.LinearApiKey), OnTracker(WorkTrackingSystems.Linear, AuthenticationMethodKeys.LinearApiKey));

            yield return Another("another Jira site", Jira((JiraUrl, Cloud)), Jira((JiraUrl, "https://other.atlassian.net")));
            yield return Another("a longer host that starts the same", Jira((JiraUrl, Cloud)), Jira((JiraUrl, $"{Cloud}.example.org")));
            yield return Another("the same host without encryption", Jira((JiraUrl, Cloud)), Jira((JiraUrl, "http://acme.atlassian.net")));
            yield return Another("the same host in capitals", Jira((JiraUrl, Cloud)), Jira((JiraUrl, "https://ACME.atlassian.net")));
            yield return Another("another path of a Jira Data Center host", Jira((JiraUrl, DataCenter)), Jira((JiraUrl, "https://jira.example.org/other")));
            yield return Another("an Azure DevOps address with a slash at the end", AzureDevOps((AzureUrl, Organisation)), AzureDevOps((AzureUrl, $"{Organisation}/")), AccessToken);
            yield return Another("an Azure DevOps address with a space at the end", AzureDevOps((AzureUrl, Organisation)), AzureDevOps((AzureUrl, $"{Organisation} ")), AccessToken);
            yield return Another("a missing address", Jira((JiraUrl, Cloud)), Jira());
            yield return Another("an address without a value", Jira((JiraUrl, Cloud)), Jira((JiraUrl, null)));
            yield return Another("an address under another option name", Jira((JiraUrl, Cloud)), Jira(("jira url", Cloud)));
            yield return Another("an address given twice, the second one different", Jira((JiraUrl, Cloud)), Jira((JiraUrl, Cloud), (JiraUrl, DataCenter)));
            yield return Another("an address given twice, the first one different", Jira((JiraUrl, Cloud)), Jira((JiraUrl, DataCenter), (JiraUrl, Cloud)));
            yield return Another("an address where none is stored", Jira(), Jira((JiraUrl, Cloud)));
            yield return Another("another tracker at the same address", Jira((JiraUrl, Cloud)), AzureDevOps((AzureUrl, Cloud)), AccessToken);
        }

        [TestCaseSource(nameof(AddressPairs))]
        public void A_secret_is_needed_again_only_for_another_address(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed, string withoutTheSecret, string secret)
        {
            var verdict = Judge(stored, proposed);
            proposed.Options.Add(Secret(secret, "typed-again"));
            var verdictWithTheSecret = Judge(stored, proposed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict, Is.EqualTo(withoutTheSecret), "WHAT: the address was judged otherwise. WHY: a changed address must not get the stored secret, and an unchanged one must not ask for it. HOW: compare the tracker and its one address, both sides brought to the same form.");
            Assert.That(verdictWithTheSecret, Is.EqualTo(withoutTheSecret == Kept ? Kept : Entered), "WHAT: with the secret typed it was judged otherwise. WHY: entering it again is all that is asked. HOW: accept a changed address once its secret came with it.");
        }

        // The stored connection always uses another method, so only the method being saved can give the answer.
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud, "Api Token")]
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraDataCenter, "Api Token")]
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraScopedToken, "Api Token")]
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraOAuth, null)]
        [TestCase(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsPat, "Personal Access Token")]
        [TestCase(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsOAuth, null)]
        [TestCase(WorkTrackingSystems.ServiceNow, AuthenticationMethodKeys.ServiceNowBasic, ServiceNowWorkTrackingOptionNames.Password)]
        [TestCase(WorkTrackingSystems.ServiceNow, "servicenow.oauth", ServiceNowWorkTrackingOptionNames.Password)]
        public void Each_sign_in_method_needs_its_own_secret_again_at_another_address(WorkTrackingSystems tracker, string method, string? secret)
        {
            var stored = At("https://former.example.org", tracker, AnotherMethodThan(tracker, method), EverySecret("stored"));
            var proposed = At("https://new.example.org", tracker, method);

            var verdict = Judge(stored, proposed);
            proposed.Options.Add(Secret(secret ?? OAuthWorkTrackingOptionNames.ClientSecret, "typed-again"));
            var verdictWithTheSecret = Judge(stored, proposed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict, Is.EqualTo(secret is null ? SignIn : Missing(secret)), "WHAT: something else is asked for. WHY: the admin must enter what is sent to the tracker's address, and no more; the client secret never goes there. HOW: read it from the options of the method being saved; a tracker with one method uses that one, whatever key was sent.");
            Assert.That(verdictWithTheSecret, Is.EqualTo(secret is null ? SignIn : Entered), "WHAT: with that secret typed it was judged otherwise. WHY: its own secret is all a method needs, and no typed secret replaces a sign-in. HOW: accept the secret of the method; a tracker with one method uses that one, whatever key was sent.");
        }

        [TestCase(WorkTrackingSystems.Jira, "", "Api Token")]
        [TestCase(WorkTrackingSystems.Jira, "jira.no-longer-known.oauth", "Api Token")]
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.AzureDevOpsOAuth, "Api Token")]
        [TestCase(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.JiraOAuth, "Personal Access Token")]
        public void A_sign_in_method_the_tracker_does_not_know_is_never_enough_at_another_address(WorkTrackingSystems tracker, string method, string secret)
        {
            var proposed = At("https://new.example.org", tracker, method);
            var withEverythingTyped = At("https://new.example.org", tracker, method, EverySecret("typed-again"));
            var withEverySecret = At("https://former.example.org", tracker, AnotherMethodThan(tracker, method), EverySecret("stored"));
            var withOnlyASignIn = At("https://former.example.org", tracker, AnotherMethodThan(tracker, method), Secret(OAuthWorkTrackingOptionNames.ClientSecret, "stored"));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(Judge(withEverySecret, proposed), Is.EqualTo(Missing(secret)), "WHAT: with every secret stored it was judged otherwise. WHY: nobody can say what such a method sends. HOW: ask for the secret of the tracker's first method that needs one.");
            Assert.That(Judge(withOnlyASignIn, proposed), Is.EqualTo(Missing(secret)), "WHAT: with only a sign-in stored it was judged otherwise. WHY: the stored sign-in belongs to the former address as well. HOW: do not let what is stored decide; ask for the secret of the tracker's first method that needs one.");
            Assert.That(Judge(withEverySecret, withEverythingTyped), Is.EqualTo(Missing(secret)), "WHAT: typed secrets were accepted. WHY: they do not say how the connection would sign in. HOW: accept a changed address only with a method of the tracker.");
        }

        [TestCase("", TestName = "A secret sent empty is not entered again")]
        [TestCase(null, TestName = "A secret sent without a value is not entered again")]
        [TestCase(StoredEncryptedToken, TestName = "The stored encrypted secret sent back is not entered again")]
        public void Only_a_newly_typed_secret_counts_as_entered(string? sent)
        {
            var stored = Jira((JiraUrl, Cloud));
            stored.Options.Add(Secret(ApiToken, StoredEncryptedToken));
            var proposed = Jira((JiraUrl, DataCenter));
            proposed.Options.Add(Secret(ApiToken, sent));

            Assert.That(Judge(stored, proposed), Is.EqualTo(Missing(ApiToken)), "WHAT: it counted as entered. WHY: only someone who knows the secret may move it to another address. HOW: count a value only when it is there and is not the stored one.");
        }

        private static string Judge(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed)
            => new ConnectionCredentials(new FakeCryptoService()).Judge(stored, proposed) switch
            {
                CredentialReentry.AddressKept => Kept,
                CredentialReentry.EnteredAgain => Entered,
                CredentialReentry.SignInNeeded => SignIn,
                CredentialReentry.SecretMissing missing => Missing([.. missing.OptionKeys]),
                var other => $"unknown verdict {other}",
            };

        private static string Missing(params string[] secrets) => $"enter again: {string.Join(", ", secrets)}";

        private static string AnotherMethodThan(WorkTrackingSystems tracker, string method) => (tracker, method) switch
        {
            (WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraOAuth) => AuthenticationMethodKeys.JiraCloud,
            (WorkTrackingSystems.Jira, _) => AuthenticationMethodKeys.JiraOAuth,
            (WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsOAuth) => AuthenticationMethodKeys.AzureDevOpsPat,
            (WorkTrackingSystems.AzureDevOps, _) => AuthenticationMethodKeys.AzureDevOpsOAuth,
            _ => string.Empty,
        };

        private static TestCaseData Same(string proposal, WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed)
            => new TestCaseData(stored, proposed, Kept, ApiToken).SetName($"The stored secret still fits {proposal}");

        private static TestCaseData Another(string proposal, WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed, string? secret = null)
            => new TestCaseData(stored, proposed, Missing(secret ?? ApiToken), secret ?? ApiToken).SetName($"The secret is needed again for {proposal}");

        private static WorkTrackingSystemConnectionOption[] EverySecret(string value)
            => [Secret(ApiToken, value), Secret(AccessToken, value), Secret(ServiceNowWorkTrackingOptionNames.Password, value), Secret(OAuthWorkTrackingOptionNames.ClientSecret, value)];

        private static WorkTrackingSystemConnection At(string address, WorkTrackingSystems tracker, string method, params WorkTrackingSystemConnectionOption[] secrets)
        {
            var addressOption = tracker switch
            {
                WorkTrackingSystems.Jira => JiraUrl,
                WorkTrackingSystems.AzureDevOps => AzureUrl,
                _ => ServiceNowWorkTrackingOptionNames.InstanceUrl,
            };
            var connection = OnTracker(tracker, method, (addressOption, address));
            connection.Options.AddRange(secrets);
            return connection;
        }

        private static WorkTrackingSystemConnection Jira(params (string Key, string? Value)[] options)
            => OnTracker(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud, options);

        private static WorkTrackingSystemConnection AzureDevOps(params (string Key, string? Value)[] options)
            => OnTracker(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsPat, options);

        private static WorkTrackingSystemConnection OnTracker(WorkTrackingSystems tracker, string method, params (string Key, string? Value)[] options)
        {
            var connection = new WorkTrackingSystemConnection { Id = 7, Name = "Acme", WorkTrackingSystem = tracker, AuthenticationMethodKey = method };
            connection.Options.AddRange(options.Select(option => new WorkTrackingSystemConnectionOption { Key = option.Key, Value = option.Value! }));
            return connection;
        }

        private static WorkTrackingSystemConnectionOption Secret(string key, string? value) => new() { Key = key, Value = value!, IsSecret = true };
    }
}
