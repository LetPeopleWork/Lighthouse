using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth.OAuthScenario;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth
{
    [TestFixture]
    public class StoredOAuthGrantTest
    {
        private Mock<IOAuthCredentialStore> credentialRepositoryMock = null!;
        private FakeTimeProvider timeProvider = null!;

        [SetUp]
        public void SetUp()
        {
            credentialRepositoryMock = new Mock<IOAuthCredentialStore>();
            timeProvider = new FakeTimeProvider(Now);
        }

        [Test]
        public async Task DisconnectAsync_ExistingCredential_SetsStatusDisconnectedAndClearsTokens()
        {
            var existing = new OAuthCredential
            {
                Id = 7,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "old-at",
                RefreshToken = "old-rt",
                ExpiresAt = timeProvider.GetUtcNow().AddHours(1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddDays(-1),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == existing.WorkTrackingSystemConnectionId ? existing : null);

            var sut = CreateStoredGrant();

            await sut.DisconnectAsync(ConnectionId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existing.Status, Is.EqualTo(OAuthCredentialStatus.Disconnected));
                Assert.That(existing.AccessToken, Is.Empty);
                Assert.That(existing.RefreshToken, Is.Empty);
                Assert.That(existing.UpdatedAt, Is.EqualTo(timeProvider.GetUtcNow()));
            }
            credentialRepositoryMock.Verify(r => r.Update(existing), Times.Once);
            credentialRepositoryMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task A_second_sign_in_for_the_same_connection_is_refused_by_the_database()
        {
            using var harness = new ServicePortHarness();
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.WorkTrackingSystemConnections.Add(CreateOAuthConnection(ConnectionId, ProviderKey));
            context.OAuthCredentials.Add(new OAuthCredential { WorkTrackingSystemConnectionId = ConnectionId, ExpiresAt = Now, UpdatedAt = Now });
            await context.SaveChangesAsync();

            context.OAuthCredentials.Add(new OAuthCredential { WorkTrackingSystemConnectionId = ConnectionId, ExpiresAt = Now, UpdatedAt = Now });

            Assert.That(async () => await context.SaveChangesAsync(), Throws.InstanceOf<DbUpdateException>().With.InnerException.Message.Contains("UNIQUE"));
        }

        private StoredOAuthGrant CreateStoredGrant()
        {
            return new StoredOAuthGrant(credentialRepositoryMock.Object, timeProvider, NullLogger<StoredOAuthGrant>.Instance);
        }
    }
}
