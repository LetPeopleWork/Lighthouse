using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>
    /// An admin saves an edited connection through the connection save, on a real database with the product's own
    /// encryption: a changed secret is stored encrypted, an edit made against a token that is no longer the stored one
    /// is refused and changes nothing, and an edit made against the current token is stored and moves the token on.
    /// </summary>
    [TestFixture]
    public class ConnectionSaveAtThePortTest
    {
        private const string TheNewSecret = "s3cret-api-token-of-the-admin";

        private const string TheNewName = "Payments Jira (edited)";

        private static readonly EncryptionKey KeyOfThisInstallation =
            new("key-this-installation", Convert.FromBase64String("2gMy+eBfMpbvIUlN9fyFHwpBNlNBpw+SVuAOmMVXsaE="));

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => harness = UnitPorts.NewHarness(RegisterTheSaveAsTheProductBuildsIt);

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_changed_secret_is_stored_encrypted_when_the_connection_is_saved()
        {
            var connectionId = await UnitPorts.AConnection(harness);

            await EditAndSave(connectionId, withToken: null);

            var stored = await StoredConnection();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.RawSecret, Is.Not.EqualTo(TheNewSecret), "WHAT: the saved secret sits in the table as the admin typed it. WHY: a stored credential must not be readable from the database. HOW: save through the context that encrypts a changed secret option.");
                Assert.That(DecryptedByTheProduct(stored.RawSecret), Is.EqualTo(TheNewSecret), "WHAT: the stored secret does not decrypt to what the admin typed. WHY: the connection must still sign in with it. HOW: encrypt the secret once, with the installation's key, and store the result.");
            }
        }

        [Test]
        public async Task An_edit_against_a_token_that_is_no_longer_the_stored_one_is_refused_and_changes_nothing()
        {
            var connectionId = await UnitPorts.AConnection(harness);
            var before = await StoredConnection();

            await Assert.ThatAsync(
                () => EditAndSave(connectionId, withToken: Guid.NewGuid()),
                Throws.TypeOf<DbUpdateConcurrencyException>(),
                "WHAT: an edit made against an old token was saved. WHY: two admins editing one connection must not overwrite each other silently. HOW: make the stored token the condition of the update.");

            var after = await StoredConnection();

            Assert.That(after, Is.EqualTo(before), "WHAT: the stored connection changed although its edit was refused. WHY: a refused edit leaves the stored row alone. HOW: do not write the row, its secret or its token.");
        }

        [Test]
        public async Task An_edit_against_the_current_token_is_stored_and_moves_the_token_on()
        {
            var connectionId = await UnitPorts.AConnection(harness);
            var before = await StoredConnection();

            await EditAndSave(connectionId, withToken: before.Token);

            var after = await StoredConnection();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(after.Name, Is.EqualTo(TheNewName), "WHAT: an edit made against the current token was not stored. WHY: the admin's change must stay. HOW: save the edited connection when the token matches.");
                Assert.That(after.Token, Is.Not.EqualTo(before.Token), "WHAT: the token did not move on after a stored edit. WHY: the next editor must see that the connection changed. HOW: give the connection a new token and compare the old one on save.");
            }
        }

        private static string DecryptedByTheProduct(string stored) => new CryptoService(new EncryptionKeyRingHolder(new EncryptionKeyRing(KeyOfThisInstallation)), Microsoft.Extensions.Logging.Abstractions.NullLogger<CryptoService>.Instance).Decrypt(stored);

        private static void RegisterTheSaveAsTheProductBuildsIt(IServiceCollection services)
        {
            services.AddSingleton<IEncryptionKeyRingHolder>(new EncryptionKeyRingHolder(new EncryptionKeyRing(KeyOfThisInstallation)));
            services.AddSingleton<ICryptoService, CryptoService>();
            services.AddSingleton(new Mock<IDomainEventDispatcher>().Object);
            services.AddSingleton(new Mock<ITerminologyService>().Object);
            services.AddScoped<DefaultsNamingFields>();
            services.AddScoped<IConnectionCredentials, ConnectionCredentials>();
            services.AddScoped<IConnectionSaveService, ConnectionSaveService>();
        }

        private async Task EditAndSave(int connectionId, Guid? withToken)
        {
            using var scope = harness.NewScope();
            var save = scope.ServiceProvider.GetRequiredService<IConnectionSaveService>();
            var handle = (await save.Open(connectionId, CancellationToken.None))!;
            handle.Connection.Name = TheNewName;
            handle.Connection.Options.Single(option => option.Key == JiraWorkTrackingOptionNames.ApiToken).Value = TheNewSecret;

            await save.Commit(handle, withToken, false, CancellationToken.None);
        }

        private async Task<StoredConnectionState> StoredConnection()
        {
            using var scope = harness.NewScope();
            var connection = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(candidate => candidate.Options)
                .SingleAsync();

            return new StoredConnectionState(connection.Name, connection.ConcurrencyToken, connection.Options.Single(option => option.Key == JiraWorkTrackingOptionNames.ApiToken).Value);
        }

        private sealed record StoredConnectionState(string Name, Guid Token, string RawSecret);
    }
}
