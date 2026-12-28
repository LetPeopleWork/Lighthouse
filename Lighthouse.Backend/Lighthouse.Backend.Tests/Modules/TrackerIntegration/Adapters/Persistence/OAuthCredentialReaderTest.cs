using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Persistence
{
    /// <summary>
    /// Which stored sign-in a caller is given for a connection, over the rows of a real database: two connections are
    /// signed in, a third is not.
    /// </summary>
    [TestFixture]
    public class OAuthCredentialReaderTest
    {
        private readonly CapturedMaterialisations readFromTheDatabase = new();

        private ServicePortHarness harness = null!;

        private int payments;

        private int billing;

        private int neverSignedIn;

        [SetUp]
        public void GiveTheTestItsOwnDatabase()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddScoped<IOAuthCredentialReader, OAuthCredentialReader>();
                CapturedMaterialisations.CountInto(services, readFromTheDatabase);
            });
            payments = StoredConnection("Payments");
            billing = StoredConnection("Billing");
            neverSignedIn = StoredConnection("Archive");

            // Stored in the other order, so that no sign-in carries the id of its connection by chance.
            StoreASignIn(billing, "access-billing");
            StoreASignIn(payments, "access-payments");
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public void Every_stored_sign_in_is_listed_under_its_connection()
        {
            using var scope = harness.NewScope();

            var listed = ReaderOf(scope).AllByConnection();

            Assert.That(
                listed.Select(entry => (entry.Key, entry.Value.AccessToken)),
                Is.EquivalentTo(new[] { (payments, "access-payments"), (billing, "access-billing") }),
                "WHAT: the list lacks a stored sign-in or holds it under another connection. WHY: the list of connections shows from it which one has to be signed in again. HOW: list every stored sign-in under the id of its connection.");
        }

        [Test]
        public void The_sign_in_of_one_connection_is_found_without_reading_the_others()
        {
            using var scope = harness.NewScope();
            readFromTheDatabase.StartListening();

            var found = ReaderOf(scope).FindForConnection(payments);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(found?.AccessToken, Is.EqualTo("access-payments"), "WHAT: another sign-in than the one of the connection was found. WHY: its rights decide what is written to the tracker. HOW: find the sign-in by the id of the connection.");
                Assert.That(readFromTheDatabase.Of<OAuthCredential>(), Is.EqualTo(1), "WHAT: the sign-ins of other connections were read too. WHY: this runs on every write to a tracker. HOW: let the database pick the row.");
            }
        }

        [Test]
        public void A_connection_nobody_signed_in_has_no_sign_in()
        {
            using var scope = harness.NewScope();

            Assert.That(ReaderOf(scope).FindForConnection(neverSignedIn), Is.Null, "WHAT: a sign-in was found for a connection nobody signed in. WHY: callers would treat it as signed in. HOW: answer nothing when none is stored.");
        }

        private static IOAuthCredentialReader ReaderOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IOAuthCredentialReader>();

        private int StoredConnection(string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.WorkTrackingSystemConnections.Add(connection);
            context.SaveChanges();
            return connection.Id;
        }

        private void StoreASignIn(int connectionId, string accessToken)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.OAuthCredentials.Add(new OAuthCredential
            {
                WorkTrackingSystemConnectionId = connectionId,
                AccessToken = accessToken,
                RefreshToken = "refresh-token",
                ExpiresAt = TestToday.FrozenNow.AddHours(1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = TestToday.FrozenNow,
            });
            context.SaveChanges();
        }
    }
}
