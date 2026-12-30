using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ConnectionSaveOptionsTest
    {
        private const int ConnectionId = 12;

        private const string Address = "https://payments.example.org";

        private const string AnUnsupportedDefault = ",\"defaults\":{\"aDefaultFromANewerVersion\":5}";

        private const string AnOutdatedVersion = ",\"concurrencyToken\":\"0b7f5a52-6a0c-4f5e-9d0e-6a1f4c1f2d11\"";

        private static readonly string[] TheAddressAndTheSecret = ["Jira Url", "Api Token"];

        private static readonly string[] TheSecret = ["the-stored-secret"];

        private static readonly string[] TheValueSentLast = ["60"];

        private readonly List<(string Name, string SignInMethod, List<(string Key, string? Value, bool IsSecret, bool IsOptional)> Settings)> storedSaves = [];

        private WorkTrackingSystemConnection stored = null!;

        [SetUp]
        public void AStoredJiraConnection()
        {
            storedSaves.Clear();
            stored = new WorkTrackingSystemConnection
            {
                Id = ConnectionId,
                Name = "Payments",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud,
            };
            stored.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Jira Url", Value = Address });
            stored.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Username", Value = "someone", IsOptional = true });
            stored.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Api Token", Value = "the-stored-secret", IsSecret = true });
        }

        [Test]
        public async Task A_plain_setting_left_out_of_a_save_is_removed_and_the_others_stay()
        {
            await Save($$"""[{"key":"Jira Url","value":"{{Address}}"},{"key":"Api Token","value":"","isSecret":true}]""");

            Assert.That(TheOnlySave().Settings.Select(setting => setting.Key), Is.EquivalentTo(TheAddressAndTheSecret),
                "Only the plain setting that was not sent may go: this is how a setting of the former sign-in method leaves the connection.");
        }

        [Test]
        public async Task An_empty_list_of_settings_removes_every_plain_setting_of_a_connection_without_an_address_and_keeps_its_secret()
        {
            stored.WorkTrackingSystem = WorkTrackingSystems.Linear;
            stored.Options.RemoveAll(option => option.Key == "Jira Url");

            await Save("[]");

            Assert.That(TheOnlySave().Settings.Select(setting => setting.Value), Is.EqualTo(TheSecret),
                "An empty list says that no plain setting is left. It is not the same as a save that does not mention them.");
        }

        [Test]
        public async Task A_stored_secret_left_out_of_a_save_keeps_its_value()
        {
            await Save($$"""[{"key":"Jira Url","value":"{{Address}}"},{"key":"Username","value":"someone"}]""");

            Assert.That(TheOnlySave().Settings, Does.Contain(("Api Token", "the-stored-secret", true, false)),
                "A caller never reads a secret, so it cannot send it back. Leaving it out must neither remove nor blank it.");
        }

        [Test]
        public async Task A_stored_secret_sent_without_a_value_keeps_its_value_even_when_it_is_not_marked_as_a_secret()
        {
            await Save($$"""[{"key":"Jira Url","value":"{{Address}}"},{"key":"Api Token","value":null}]""");

            Assert.That(TheOnlySave().Settings, Does.Contain(("Api Token", "the-stored-secret", true, false)),
                "Whether a setting is a secret is known from what is stored, not from what a caller claims.");
        }

        [Test]
        public async Task A_plain_setting_sent_blank_is_stored_blank()
        {
            await Save($$"""[{"key":"Jira Url","value":"{{Address}}"},{"key":"Username","value":""}]""");

            Assert.That(TheOnlySave().Settings, Does.Contain(("Username", "", false, true)),
                "Only a secret keeps its value when it is sent blank. A plain setting is shown to the admin, so a blank one was cleared on purpose.");
        }

        [Test]
        public async Task A_save_replaces_the_values_of_stored_settings_but_not_whether_they_are_secret_or_optional()
        {
            await Save($$"""
                [{"key":"Jira Url","value":"{{Address}}"},
                 {"key":"Username","value":"someone-else","isSecret":true,"isOptional":false},
                 {"key":"Api Token","value":"a-new-secret","isSecret":false,"isOptional":true}]
                """);

            Assert.That(TheOnlySave().Settings, Is.EquivalentTo(new[]
            {
                ("Jira Url", Address, false, false),
                ("Username", "someone-else", false, true),
                ("Api Token", "a-new-secret", true, false),
            }), "A secret that lost its mark would be stored unencrypted and shown to whoever reads the connection.");
        }

        [Test]
        public async Task A_setting_the_connection_did_not_have_is_added_with_its_secret_and_optional_marks()
        {
            await Save($$"""
                [{"key":"Jira Url","value":"{{Address}}"},
                 {"key":"Client Secret","value":"typed-now","isSecret":true},
                 {"key":"Request Timeout In Seconds","value":"30","isOptional":true}]
                """);

            Assert.That(TheOnlySave().Settings, Is.SupersetOf(new[]
            {
                ("Client Secret", "typed-now", true, false),
                ("Request Timeout In Seconds", "30", false, true),
            }));
        }

        [Test]
        public async Task A_new_setting_sent_twice_is_stored_once_with_the_value_sent_last()
        {
            await Save($$"""
                [{"key":"Jira Url","value":"{{Address}}"},
                 {"key":"Request Timeout In Seconds","value":"30"},
                 {"key":"Request Timeout In Seconds","value":"60"}]
                """);

            Assert.That(TheOnlySave().Settings.Where(setting => setting.Key == "Request Timeout In Seconds").Select(setting => setting.Value), Is.EqualTo(TheValueSentLast),
                "A connection that holds a setting twice can no longer be saved.");
        }

        [Test]
        public async Task A_Jira_address_is_stored_without_its_trailing_slash_even_when_the_save_names_another_tracker()
        {
            await Save($$"""[{"key":"Jira Url","value":"{{Address}}/"}]""", tracker: WorkTrackingSystems.AzureDevOps);

            Assert.That(TheOnlySave().Settings, Does.Contain(("Jira Url", Address, false, false)),
                "A save cannot change the tracker of a connection, so the stored tracker decides how its address is written.");
        }

        [Test]
        public async Task A_new_name_a_new_sign_in_method_and_new_settings_are_stored_together_in_one_save()
        {
            await Save(
                $$"""[{"key":"Jira Url","value":"{{Address}}"},{"key":"Username","value":"someone-else"}]""",
                name: "Payments live",
                signInMethod: AuthenticationMethodKeys.JiraDataCenter);

            var saved = TheOnlySave();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(saved.Name, Is.EqualTo("Payments live"));
                Assert.That(saved.SignInMethod, Is.EqualTo(AuthenticationMethodKeys.JiraDataCenter));
                Assert.That(saved.Settings, Does.Contain(("Username", "someone-else", false, true)));
            }
        }

        [Test]
        public async Task A_save_without_the_options_is_told_which_field_is_missing_and_changes_nothing()
        {
            var result = await SaveWithoutTheOptions();

            var problem = result.Result.TheProblem() as ValidationProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Errors["options"].Single(), Is.EqualTo("This save leaves out the options, which hold the connection's address. Send them as they were read."));
                ThenTheConnectionIsAsItWas();
            }
        }

        [Test]
        public async Task A_save_with_an_unsupported_default_is_refused_for_the_default_before_its_missing_options_and_changes_nothing()
        {
            var result = await SaveWithoutTheOptions(alsoSent: AnUnsupportedDefault);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result.TheProblem()?.Title, Is.EqualTo("This connection cannot hold these defaults."));
                ThenTheConnectionIsAsItWas();
            }
        }

        [Test]
        public void A_save_of_an_outdated_copy_is_refused_as_outdated_before_anything_else_it_gets_wrong_and_changes_nothing()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => SaveWithoutTheOptions(alsoSent: $"{AnUnsupportedDefault}{AnOutdatedVersion}"), Throws.TypeOf<DbUpdateConcurrencyException>(),
                    "The admin looks at an old copy, so advice about what that copy sends would be about a connection that no longer looks like this.");
                ThenTheConnectionIsAsItWas();
            }
        }

        [Test]
        public async Task A_save_that_needs_the_secret_again_says_that_the_address_changed()
        {
            var result = await Save("""[{"key":"Jira Url","value":"https://other.example.org"},{"key":"Api Token","value":"","isSecret":true}]""");

            Assert.That(result.Result.TheProblem()?.Title, Is.EqualTo("The address of this connection changed."));
        }

        private (string Name, string SignInMethod, List<(string Key, string? Value, bool IsSecret, bool IsOptional)> Settings) TheOnlySave()
        {
            Assert.That(storedSaves, Has.Count.EqualTo(1), "The save must be accepted and stored exactly once.");
            return storedSaves[0];
        }

        private void ThenTheConnectionIsAsItWas()
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(storedSaves, Is.Empty, "A refused save stores nothing.");
            Assert.That(stored.Name, Is.EqualTo("Payments"), "A save is refused before it touches the connection's name.");
            Assert.That(stored.AuthenticationMethodKey, Is.EqualTo(AuthenticationMethodKeys.JiraCloud), "A save is refused before it touches the connection's sign-in method.");
            Assert.That(SettingsOf(stored), Is.EquivalentTo(new[]
            {
                ("Jira Url", Address, false, false),
                ("Username", "someone", false, true),
                ("Api Token", "the-stored-secret", true, false),
            }), "A save is refused before it touches the connection's settings.");
        }

        private static List<(string Key, string? Value, bool IsSecret, bool IsOptional)> SettingsOf(WorkTrackingSystemConnection connection)
            => [.. connection.Options.Select(option => (option.Key, option.Value, option.IsSecret, option.IsOptional))];

        private Task<ActionResult<WorkTrackingSystemConnectionDto>> SaveWithoutTheOptions(string alsoSent = "")
            => Save(options: null, name: "Payments live", signInMethod: AuthenticationMethodKeys.JiraDataCenter, alsoSent: alsoSent);

        private Task<ActionResult<WorkTrackingSystemConnectionDto>> Save(
            string? options,
            string name = "Payments",
            string signInMethod = AuthenticationMethodKeys.JiraCloud,
            WorkTrackingSystems tracker = WorkTrackingSystems.Jira,
            string alsoSent = "")
        {
            var sentOptions = options is null ? string.Empty : $",\"options\":{options}";
            var sent = JsonSerializer.Deserialize<WorkTrackingSystemConnectionDto>(
                $$"""{"id":{{ConnectionId}},"name":"{{name}}","workTrackingSystem":{{(int)tracker}},"authenticationMethodKey":"{{signInMethod}}"{{sentOptions}}{{alsoSent}}}""",
                JsonSerializerOptions.Web)!;
            return TheController().UpdateWorkTrackingSystemConnectionAsync(ConnectionId, sent);
        }

        private WorkTrackingSystemConnectionController TheController()
        {
            var reader = new Mock<IConnectionReader>();
            reader.Setup(connections => connections.Find(ConnectionId)).Returns(stored);
            var store = new Mock<IConnectionStore>();
            store.Setup(connections => connections.SaveChanges())
                .Callback(() => storedSaves.Add((stored.Name, stored.AuthenticationMethodKey, SettingsOf(stored))))
                .Returns(Task.CompletedTask);
            var structure = Mock.Of<IOrganisationStructureQuery>();
            var units = new UnitReader(UnitRepositoryDoubles.Teams().Object, UnitRepositoryDoubles.Portfolios().Object, structure);

            var connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(tracker => tracker.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            var connectors = new Mock<IWorkTrackingConnectorFactory>();
            connectors.Setup(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);

            var additionalFields = new AdditionalFieldsInASave(
                new PredefinedAdditionalFields(connectors.Object), new DefaultsNamingFields(Mock.Of<ITerminologyService>(), structure), units);
            var saves = new ConnectionSaveService(
                reader.Object, store.Object, new ConnectionCredentials(Mock.Of<ICryptoService>()), additionalFields, units,
                Mock.Of<IDomainEventDispatcher>(), Mock.Of<ILogger<ConnectionSaveService>>());

            return new WorkTrackingSystemConnectionController(
                reader.Object, new ConnectionRemoval(reader.Object, store.Object, new ConnectionInUsePolicy(units)), connectors.Object, ConnectionChangesOver.TheseSaves(saves, connectors.Object, Mock.Of<ILicenseService>()))
                .AnsweringWithProblemDetails();
        }
    }
}
