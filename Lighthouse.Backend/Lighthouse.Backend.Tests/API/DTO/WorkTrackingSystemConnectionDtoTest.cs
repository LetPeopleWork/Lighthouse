using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class WorkTrackingSystemConnectionDtoTest
    {
        [Test]
        public void Create_SetsIdAndNameCorrect()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection();
            workTrackingSystemConnection.Id = 37;
            workTrackingSystemConnection.Name = "My Connect";
            workTrackingSystemConnection.WorkTrackingSystem = WorkTrackingSystems.AzureDevOps;

            var subject = new WorkTrackingSystemConnectionDto(workTrackingSystemConnection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.Id, Is.EqualTo(workTrackingSystemConnection.Id));
                Assert.That(subject.Name, Is.EqualTo(workTrackingSystemConnection.Name));
                Assert.That(subject.WorkTrackingSystem, Is.EqualTo(workTrackingSystemConnection.WorkTrackingSystem));
            };
        }

        [Test]
        public void Create_SetsTrackingOptions()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection();
            workTrackingSystemConnection.Options.Add(new WorkTrackingSystemConnectionOption());

            var subject = new WorkTrackingSystemConnectionDto(workTrackingSystemConnection);

            Assert.That(subject.Options, Has.Count.EqualTo(1));
        }

        [Test]
        public void Create_SetsAuthenticationMethodKey()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection
            {
                AuthenticationMethodKey = "ado.pat"
            };

            var subject = new WorkTrackingSystemConnectionDto(workTrackingSystemConnection);

            Assert.That(subject.AuthenticationMethodKey, Is.EqualTo("ado.pat"));
        }

        [Test]
        public void Create_AuthenticationMethodKey_WhenEmpty_RemainsEmpty()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection();

            var subject = new WorkTrackingSystemConnectionDto(workTrackingSystemConnection);

            Assert.That(subject.AuthenticationMethodKey, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Create_SetsAdditionalFieldDefinitions()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection();
            workTrackingSystemConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
            {
                Id = 42,
                DisplayName = "Iteration Path",
                Reference = "System.IterationPath"
            });

            var subject = new WorkTrackingSystemConnectionDto(workTrackingSystemConnection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.AdditionalFieldDefinitions, Has.Count.EqualTo(1));
                Assert.That(subject.AdditionalFieldDefinitions[0].DisplayName, Is.EqualTo("Iteration Path"));
                Assert.That(subject.AdditionalFieldDefinitions[0].Reference, Is.EqualTo("System.IterationPath"));
                Assert.That(subject.AdditionalFieldDefinitions[0].Id, Is.EqualTo(42));
            }
        }

        [Test]
        public void Create_AdditionalFieldDefinitions_PreservesId()
        {
            var field = new AdditionalFieldDefinition
            {
                Id = 123,
                DisplayName = "Field Name",
                Reference = "field.ref"
            };
            var workTrackingSystemConnection = new WorkTrackingSystemConnection();
            workTrackingSystemConnection.AdditionalFieldDefinitions.Add(field);

            var subject = new WorkTrackingSystemConnectionDto(workTrackingSystemConnection);

            Assert.That(subject.AdditionalFieldDefinitions[0].Id, Is.EqualTo(123));
        }

        [TestCase(AuthenticationMethodKeys.AzureDevOpsOAuth, true, TestName = "The connection list asks for a sign-in on an Azure DevOps connection nobody signed in to")]
        [TestCase(AuthenticationMethodKeys.JiraOAuth, true, TestName = "The connection list asks for a sign-in on a Jira connection nobody signed in to")]
        [TestCase(AuthenticationMethodKeys.AzureDevOpsPat, false, TestName = "The connection list asks for no sign-in on a connection that uses a token")]
        public void TheConnectionListAsksForASignInWhereOneIsMissing(string authenticationMethodKey, bool expected)
        {
            var wire = WhatTheListSends(AConnection(authenticationMethodKey, WriteBack.None), credential: null);

            Assert.That(wire["requiresReconnect"]?.GetValue<bool>(), Is.EqualTo(expected),
                "The connection list must say requiresReconnect for a connection that signs in at its tracker and has no stored sign-in, and for no other, " +
                "because the settings page offers the sign-in from it and a token connection has none to renew. Set it when the sign-in was looked up and is absent.");
        }

        [Test]
        public void AnAnswerThatDidNotLookTheSignInUpDoesNotAskForOne()
        {
            var answer = new WorkTrackingSystemConnectionDto(AConnection(AuthenticationMethodKeys.JiraOAuth, WriteBack.None));

            Assert.That(answer.RequiresReconnect, Is.False,
                "Reading or saving one connection does not look its sign-in up, so the answer must not claim that it is missing. Ask for a sign-in only where it was looked up, which is the list.");
        }

        private static readonly string[] TheOptionsOfAConnectionWithALostSecret = ["Jira Url: 'https://example.test' null", "Api Token: '' Envelope", "Personal Access Token: '' Unreadable"];

        private static readonly string[] TheAddressOfEachMethod =
        [
            "ado.pat: Azure DevOps Url",
            "ado.oauth: Azure DevOps Url",
            "jira.cloud: Jira Url",
            "jira.datacenter: Jira Url",
            "jira.scopedtoken: Jira Url",
            "jira.oauth: Jira Url",
            "servicenow.basic: Instance Url",
            "kanbanascode.open: Repository Url",
            "kanbanascode.token: Repository Url",
            "kanbanascode.folder: Folder",
        ];

        private static readonly bool?[] NeitherIsClaimed = [false, false];

        private static readonly JsonSerializerOptions AsTheWireSendsIt = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        public enum WriteBack { None, Mapped }

        // Every way a connection can stand towards write consent: which sign-in it uses, what that sign-in
        // was granted (null = signed in before rights were recorded, or no sign-in at all), and whether
        // write-back is set up. Rights are shown only for an Azure DevOps or Jira OAuth sign-in, and a warning only
        // when write-back is set up on a sign-in that may only read.
        private static IEnumerable<TestCaseData> WriteConsentCases()
        {
            yield return new TestCaseData(AuthenticationMethodKeys.AzureDevOpsOAuth, true, null, WriteBack.Mapped, "ReadAndWrite", false)
                .SetName("An Azure DevOps sign-in from before rights were recorded reads and writes and needs no more consent");
            yield return new TestCaseData(AuthenticationMethodKeys.AzureDevOpsOAuth, true, WorkItemRights.Read, WriteBack.Mapped, "Read", true)
                .SetName("An Azure DevOps sign-in that may only read needs write consent once write-back is set up");
            yield return new TestCaseData(AuthenticationMethodKeys.AzureDevOpsOAuth, true, WorkItemRights.Read, WriteBack.None, "Read", false)
                .SetName("An Azure DevOps sign-in that may only read needs nothing more without write-back");
            yield return new TestCaseData(AuthenticationMethodKeys.AzureDevOpsOAuth, true, WorkItemRights.ReadAndWrite, WriteBack.Mapped, "ReadAndWrite", false)
                .SetName("An Azure DevOps sign-in granted write rights needs nothing more with write-back");
            yield return new TestCaseData(AuthenticationMethodKeys.JiraOAuth, true, null, WriteBack.Mapped, "Read", true)
                .SetName("A Jira sign-in from before rights were recorded counts as read only and needs write consent once write-back is set up");
            yield return new TestCaseData(AuthenticationMethodKeys.JiraOAuth, true, WorkItemRights.Read, WriteBack.None, "Read", false)
                .SetName("A Jira sign-in that may only read needs nothing more without write-back");
            yield return new TestCaseData(AuthenticationMethodKeys.JiraOAuth, true, WorkItemRights.ReadAndWrite, WriteBack.Mapped, "ReadAndWrite", false)
                .SetName("A Jira sign-in granted write rights needs nothing more with write-back");
            yield return new TestCaseData(AuthenticationMethodKeys.JiraOAuth, false, null, WriteBack.Mapped, null, false)
                .SetName("A Jira OAuth connection not signed in yet shows no rights and needs no write consent");
            yield return new TestCaseData(AuthenticationMethodKeys.AzureDevOpsPat, false, null, WriteBack.Mapped, null, false)
                .SetName("A personal access token connection shows no rights and needs no write consent");
            yield return new TestCaseData(AuthenticationMethodKeys.AzureDevOpsPat, true, WorkItemRights.Read, WriteBack.Mapped, null, false)
                .SetName("A connection that changed from a sign-in to a token shows no rights of the sign-in it left behind and asks for no consent");
        }

        [TestCaseSource(nameof(WriteConsentCases))]
        public void TheConnectionListSaysWhichRightsTheSignInHoldsAndWhetherWriteBackNeedsMore(
            string authenticationMethodKey,
            bool hasSignedIn,
            WorkItemRights? grantedAtSignIn,
            WriteBack writeBack,
            string? expectedRights,
            bool expectedNeedsWriteConsent)
        {
            var connection = AConnection(authenticationMethodKey, writeBack);
            var credential = hasSignedIn ? new OAuthCredential { WorkTrackingSystemConnectionId = 7, GrantedRights = grantedAtSignIn } : null;

            var wire = WhatTheListSends(connection, credential);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(wire["grantedRights"]?.GetValue<string>(), Is.EqualTo(expectedRights),
                    "The connection list must name the rights the sign-in holds as Read or ReadAndWrite for an Azure DevOps or Jira OAuth sign-in, and nothing for any other connection, " +
                    "because the settings page shows a Rights line from it. Set grantedRights from the stored credential's write consent.");
                Assert.That(wire["needsWriteConsent"]?.GetValue<bool>(), Is.EqualTo(expectedNeedsWriteConsent),
                    "The connection list must say needsWriteConsent (true or false, never missing) because the warning with Sign in again shows from it. " +
                    "Set it to whether the credential lacks the rights the connection's write-back needs.");
            }
        }

        [Test]
        public void ASavedConnectionCannotClaimRightsItsSignInWasNotGranted()
        {
            const string savedBody = """
                {"id":7,"name":"Fabrikam","workTrackingSystem":"AzureDevOps","authenticationMethodKey":"ado.oauth","grantedRights":"ReadAndWrite","needsWriteConsent":true}
                """;

            var saved = JsonSerializer.Deserialize<WorkTrackingSystemConnectionDto>(savedBody, AsTheWireSendsIt)!;
            var wire = JsonNode.Parse(JsonSerializer.Serialize(saved, AsTheWireSendsIt))!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(wire["grantedRights"]?.GetValue<string>(), Is.Null,
                    "A body sent to save a connection must not set the rights its sign-in holds, because only the server knows what was granted. Keep the grantedRights setter private.");
                Assert.That(wire["needsWriteConsent"]?.GetValue<bool>(), Is.False,
                    "A body sent to save a connection must not set needsWriteConsent, because the server works it out. Keep its setter private so it stays false and is still sent.");
            }
        }

        [Test]
        public void TheConnectionListSaysWhichStoredSecretCannotBeReadAndSendsNoSecret()
        {
            var connection = AConnection(AuthenticationMethodKeys.JiraCloud, WriteBack.None);
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Jira Url", Value = "https://example.test" });
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Api Token", Value = CryptoWith("key-in-use", 1).Encrypt("still-reads"), IsSecret = true });
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Personal Access Token", Value = CryptoWith("key-that-is-gone", 2).Encrypt("lost"), IsSecret = true });

            var wire = WhatTheListSends(connection, credential: null);

            var options = wire["options"]!.AsArray().Select(option => $"{option!["key"]}: '{option["value"]}' {(option.AsObject().TryGetPropertyValue("secretState", out var state) ? state?.GetValue<string>() ?? "null" : "left out")}");
            Assert.That(options, Is.EqualTo(TheOptionsOfAConnectionWithALostSecret),
                "The connection list must name the one secret this instance can no longer read, so the page asks for that one and no other, must send every secret empty, " +
                "and must carry secretState as null on an option that is no secret. Read each secret's state with the keys in use.");
        }

        [Test]
        public void EachSignInMethodSaysWhichOfItsOptionsIsTheAddress()
        {
            var flagged = new List<string>();
            var unsaid = new List<string>();
            foreach (var tracker in Enum.GetValues<WorkTrackingSystems>())
            {
                var wire = WhatTheListSends(new WorkTrackingSystemConnection { WorkTrackingSystem = tracker }, credential: null);
                foreach (var method in wire["availableAuthenticationMethods"]!.AsArray())
                {
                    var options = method!["options"]!.AsArray();
                    flagged.AddRange(options.Where(option => option!["isAddress"]?.GetValue<bool>() == true).Select(option => $"{method["key"]}: {option!["key"]}"));
                    unsaid.AddRange(options.Where(option => option!["isAddress"] is null).Select(option => $"{method["key"]}: {option!["key"]}"));
                }
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(flagged, Is.EquivalentTo(TheAddressOfEachMethod),
                    "Every sign-in method of a tracker with an address must flag that one option with isAddress, because the page asks for the token again when it changes. " +
                    "Set it where the methods and their options are listed.");
                Assert.That(unsaid, Is.Empty, "Every option must carry isAddress, true or false, so its absence never has to be guessed at. Send it on each option.");
            }
        }

        [Test]
        public void ASavedConnectionCannotClaimWhichOptionIsTheAddress()
        {
            const string savedBody = """
                {"id":7,"name":"Fabrikam","workTrackingSystem":"AzureDevOps","authenticationMethodKey":"ado.pat","options":[],
                 "availableAuthenticationMethods":[{"key":"ado.pat","displayName":"Token","options":[
                   {"key":"Request Timeout In Seconds","displayName":"Timeout","isSecret":false,"isAddress":true},
                   {"key":"Azure DevOps Url","displayName":"Url","isSecret":false}]}]}
                """;

            var saved = JsonSerializer.Deserialize<WorkTrackingSystemConnectionDto>(savedBody, AsTheWireSendsIt)!;
            var options = JsonNode.Parse(JsonSerializer.Serialize(saved, AsTheWireSendsIt))!["availableAuthenticationMethods"]![0]!["options"]!.AsArray();

            Assert.That(options.Select(option => option!["isAddress"]?.GetValue<bool>()), Is.EqualTo(NeitherIsClaimed),
                "A body may leave isAddress out and must not be able to set it, because only the server knows which option decides where a secret goes. Keep its setter private.");
        }

        private static CryptoService CryptoWith(string keyId, byte filling)
            => new(new EncryptionKeyRingHolder(new EncryptionKeyRing(new EncryptionKey(keyId, Enumerable.Repeat(filling, 32).ToArray()))), NullLogger<CryptoService>.Instance);

        private static WorkTrackingSystemConnection AConnection(string authenticationMethodKey, WriteBack writeBack)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Id = 7,
                Name = "Fabrikam",
                WorkTrackingSystem = authenticationMethodKey == AuthenticationMethodKeys.JiraOAuth ? WorkTrackingSystems.Jira : WorkTrackingSystems.AzureDevOps,
                AuthenticationMethodKey = authenticationMethodKey,
            };

            if (writeBack == WriteBack.Mapped)
            {
                connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition());
            }

            return connection;
        }

        private static JsonNode WhatTheListSends(WorkTrackingSystemConnection connection, OAuthCredential? credential)
        {
            var reader = Mock.Of<IConnectionReader>(connections => connections.All() == new[] { connection });
            var stored = new Dictionary<int, OAuthCredential>();
            if (credential is not null)
            {
                stored[connection.Id] = credential;
            }

            var signIns = Mock.Of<IOAuthCredentialReader>(credentials => credentials.AllByConnection() == stored);
            var listed = new ConnectionList(reader, signIns, CryptoWith("key-in-use", 1)).All().Single();

            return JsonNode.Parse(JsonSerializer.Serialize(new WorkTrackingSystemConnectionDto(connection, listed), AsTheWireSendsIt))!;
        }
    }
}
