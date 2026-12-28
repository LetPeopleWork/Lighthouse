using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using System.Net;
using System.Text;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth.OAuthScenario;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth
{
    [TestFixture]
    public class FreshOAuthTokenTest
    {
        private const string ActiveKeyId = "key-active";

        private const string OffRingKeyId = "key-not-on-the-ring";

        // Throwing and sending nothing are two different facts. A refresh that posted the stored bytes to
        // the identity provider and only then failed would satisfy a test that asked no more than "did it
        // throw", and it would still have put a value nobody here could read on the wire.
        private const string NothingWentOut =
            "The refresh must reach the identity provider with no request at all, not merely fail after one.";

        // Marking the credential failed here would tell the operator the provider turned us away, which is
        // the misattribution that sends them off to re-issue a token that was never the problem.
        private const string NotARefusedCredential =
            "A stored token the instance cannot read is a key problem, so the credential must not be recorded as one the provider refused.";

        private static readonly byte[] ActiveKeyMaterial = Convert.FromBase64String("aXhZdXd5+OeT8kjKP2gB7UdqMEB3RY4LQMI2yffxDEw=");

        private static readonly byte[] OffRingKeyMaterial = Convert.FromBase64String("jcZatOnLrOP2HUMH4s43VB5Ci7uiCipa3odpR0edbKg=");

        private const string RenewedAccessToken = "access-token-from-the-identity-provider";

        private const string RenewedRefreshToken = "refresh-token-from-the-identity-provider";

        private Mock<IOAuthProviderRegistry> providerRegistryMock = null!;
        private Mock<IOAuthProvider> providerMock = null!;
        private Mock<IConnectionReader> connectionReaderMock = null!;
        private Mock<IOAuthCredentialStore> credentialRepositoryMock = null!;
        private Mock<ICryptoService> cryptoServiceMock = null!;
        private FakeTimeProvider timeProvider = null!;

        [SetUp]
        public void SetUp()
        {
            providerMock = AProvider();
            providerRegistryMock = ARegistryHolding(providerMock.Object);
            connectionReaderMock = new Mock<IConnectionReader>();
            credentialRepositoryMock = new Mock<IOAuthCredentialStore>();
            cryptoServiceMock = ACryptoServiceThatReadsTheStoredClient();
            timeProvider = new FakeTimeProvider(Now);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ValidCredential_ReturnsDecryptedAccessToken()
        {
            cryptoServiceMock.Setup(c => c.Decrypt("encrypted-at")).Returns("plain-at");

            var credential = new OAuthCredential
            {
                Id = 7,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "encrypted-at",
                RefreshToken = "encrypted-rt",
                ExpiresAt = timeProvider.GetUtcNow().AddHours(1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow(),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            var sut = CreateFreshToken();

            var token = await sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            Assert.That(token, Is.EqualTo("plain-at"));
        }

        [Test]
        public async Task EnsureFreshTokenAsync_NoCredential_ThrowsInvalidOperationException()
        {
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns((OAuthCredential?)null);

            var sut = CreateFreshToken();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));
        }

        [Test]
        public async Task EnsureFreshTokenAsync_RefreshFailedCredential_ThrowsOAuthCredentialNotValidException()
        {
            var credential = new OAuthCredential
            {
                Id = 7,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "stored-at",
                RefreshToken = "stored-rt",
                ExpiresAt = timeProvider.GetUtcNow().AddHours(1),
                Status = OAuthCredentialStatus.RefreshFailed,
                UpdatedAt = timeProvider.GetUtcNow(),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            var sut = CreateFreshToken();

            await Assert.ThrowsAsync<OAuthCredentialNotValidException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ExpiresMoreThan5MinutesAway_ReturnsCachedTokenWithoutRefresh()
        {
            cryptoServiceMock.Setup(c => c.Decrypt("enc-access-token")).Returns("plain-access-token");

            var credential = new OAuthCredential
            {
                Id = 11,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "enc-access-token",
                RefreshToken = "enc-refresh-token",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(5).AddSeconds(1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow(),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            var sut = CreateFreshToken();

            var token = await sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            Assert.That(token, Is.EqualTo("plain-access-token"));
            providerMock.Verify(
                p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()),
                Times.Never);
            credentialRepositoryMock.Verify(r => r.Update(It.IsAny<OAuthCredential>()), Times.Never);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ExpiresWithin5Minutes_RefreshesOnceAndPersistsNewTokens()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);

            cryptoServiceMock.Setup(c => c.Decrypt("enc-rt-old")).Returns("plain-rt-old");

            var credential = new OAuthCredential
            {
                Id = 13,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "enc-at-old",
                RefreshToken = "enc-rt-old",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(4).AddSeconds(59),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddMinutes(-10),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            var newExpiry = timeProvider.GetUtcNow().AddHours(1);
            providerMock
                .Setup(p => p.RefreshTokenAsync(
                    It.Is<OAuthRefreshContext>(ctx =>
                        ctx.RefreshToken == "plain-rt-old"
                        && ctx.ClientId == PlaintextClientId
                        && ctx.ClientSecret == PlaintextClientSecret),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OAuthTokens("plain-at-new", "plain-rt-new", newExpiry));

            var sut = CreateFreshToken();

            var token = await sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(token, Is.EqualTo("plain-at-new"));
                Assert.That(credential.AccessToken, Is.EqualTo("plain-at-new"));
                Assert.That(credential.RefreshToken, Is.EqualTo("plain-rt-new"));
                Assert.That(credential.ExpiresAt, Is.EqualTo(newExpiry));
                Assert.That(credential.UpdatedAt, Is.EqualTo(timeProvider.GetUtcNow()));
            }
            providerMock.Verify(
                p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()),
                Times.Once);
            credentialRepositoryMock.Verify(r => r.Update(credential), Times.Once);
            credentialRepositoryMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ConcurrentCallers_DoubleCheckUnderLockSkipsRedundantRefresh()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);

            cryptoServiceMock.Setup(c => c.Decrypt("enc-rt-old")).Returns("plain-rt-old");
            cryptoServiceMock.Setup(c => c.Decrypt("plain-at-new")).Returns("plain-at-new");

            var credential = new OAuthCredential
            {
                Id = 17,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "enc-at-old",
                RefreshToken = "enc-rt-old",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(2),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddMinutes(-10),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            var refreshGate = new TaskCompletionSource<OAuthTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
            var newExpiry = timeProvider.GetUtcNow().AddHours(1);
            providerMock
                .Setup(p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()))
                .Returns(() => refreshGate.Task);

            var sut = CreateFreshToken();

            var caller1 = sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);
            var caller2 = sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);
            var caller3 = sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            refreshGate.SetResult(new OAuthTokens("plain-at-new", "plain-rt-new", newExpiry));

            var tokens = await Task.WhenAll(caller1, caller2, caller3);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tokens[0], Is.EqualTo("plain-at-new"));
                Assert.That(tokens[1], Is.EqualTo("plain-at-new"));
                Assert.That(tokens[2], Is.EqualTo("plain-at-new"));
            }
            providerMock.Verify(
                p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_SemaphoreWaitTimesOut_ThrowsOAuthRefreshTimeoutException()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);

            cryptoServiceMock.Setup(c => c.Decrypt("enc-rt")).Returns("plain-rt");
            cryptoServiceMock.Setup(c => c.Encrypt("plain-at-new")).Returns("enc-at-new");
            cryptoServiceMock.Setup(c => c.Encrypt("plain-rt-new")).Returns("enc-rt-new");

            var credential = new OAuthCredential
            {
                Id = 19,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "enc-at",
                RefreshToken = "enc-rt",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(2),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddMinutes(-10),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            var blocker = new TaskCompletionSource<OAuthTokens>(TaskCreationOptions.RunContinuationsAsynchronously);
            providerMock
                .Setup(p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()))
                .Returns(() => blocker.Task);

            var refreshOptions = new OAuthRefreshOptions(TimeSpan.FromMilliseconds(50));
            var sut = CreateFreshToken(refreshOptions: refreshOptions);

            var holder = sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            await Assert.ThrowsAsync<OAuthRefreshTimeoutException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            blocker.SetResult(new OAuthTokens("plain-at-new", "plain-rt-new", timeProvider.GetUtcNow().AddHours(1)));
            await holder;
        }

        [Test]
        public async Task EnsureFreshTokenAsync_RefreshSucceeds_EmitsOAuthTokenRefreshedLogEvent()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);

            cryptoServiceMock.Setup(c => c.Decrypt("enc-rt-old")).Returns("plain-rt-old");
            cryptoServiceMock.Setup(c => c.Encrypt("plain-at-new")).Returns("enc-at-new");
            cryptoServiceMock.Setup(c => c.Encrypt("plain-rt-new")).Returns("enc-rt-new");

            var credential = new OAuthCredential
            {
                Id = 23,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "enc-at-old",
                RefreshToken = "enc-rt-old",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddMinutes(-10),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            providerMock
                .Setup(p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OAuthTokens("plain-at-new", "plain-rt-new", timeProvider.GetUtcNow().AddHours(1)));

            var loggerMock = new Mock<ILogger<FreshOAuthToken>>();
            var sut = CreateFreshToken(logger: loggerMock.Object);

            await sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            loggerMock.Verify(
                l => l.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("oauth.token.refreshed")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ProviderRefreshFails_PersistsCredentialAsRefreshFailed()
        {
            var credential = ArrangeRefreshFailureScenario(credentialId: 31, out _);

            var sut = CreateFreshToken();

            await Assert.ThrowsAsync<OAuthRefreshFailedException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(credential.Status, Is.EqualTo(OAuthCredentialStatus.RefreshFailed));
                Assert.That(credential.UpdatedAt, Is.EqualTo(timeProvider.GetUtcNow()));
            }
            credentialRepositoryMock.Verify(r => r.Update(credential), Times.Once);
            credentialRepositoryMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ProviderRefreshFails_EmitsRefreshFailedAndStatusChangedLogEvents()
        {
            ArrangeRefreshFailureScenario(credentialId: 37, out _);

            var loggerMock = new Mock<ILogger<FreshOAuthToken>>();
            var sut = CreateFreshToken(logger: loggerMock.Object);

            await Assert.ThrowsAsync<OAuthRefreshFailedException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            loggerMock.Verify(
                l => l.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("oauth.token.refresh_failed")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
            loggerMock.Verify(
                l => l.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("oauth.credential.status_changed")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ProviderRefreshFails_ThrowsOAuthRefreshFailedExceptionPreservingProviderExceptionAsInner()
        {
            ArrangeRefreshFailureScenario(credentialId: 41, out var providerException);

            var sut = CreateFreshToken();

            var thrown = await Assert.ThrowsAsync<OAuthRefreshFailedException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(thrown!.InnerException, Is.SameAs(providerException));
                Assert.That(thrown.Message, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ExpiresExactlyAtTheEdgeOfTheRefreshWindow_RefreshesInsteadOfTrustingTheToken()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);
            cryptoServiceMock.Setup(c => c.Decrypt("enc-rt-old")).Returns("plain-rt-old");

            var credential = new OAuthCredential
            {
                Id = 47,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "plain-at-old",
                RefreshToken = "enc-rt-old",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(5),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddMinutes(-10),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(ConnectionId))
                .Returns(credential);
            providerMock
                .Setup(p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OAuthTokens("plain-at-new", "plain-rt-new", timeProvider.GetUtcNow().AddHours(1)));

            var token = await CreateFreshToken().EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(token, Is.EqualTo("plain-at-new"));
                providerMock.Verify(
                    p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()),
                    Times.Once);
            }
        }

        [Test]
        public async Task EnsureFreshTokenAsync_ProviderSideFindsTheStoredSecretUnreadable_PropagatesAndLeavesTheCredentialValid()
        {
            var credential = ArrangeRefreshFailureScenario(credentialId: 53, out _);
            var unreadable = new UnreadableSecretException(SecretState.Unreadable, null);
            providerMock
                .Setup(p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(unreadable);

            var thrown = await Assert.ThrowsAsync<UnreadableSecretException>(
                () => CreateFreshToken().EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(thrown, Is.SameAs(unreadable));
                Assert.That(credential.Status, Is.EqualTo(OAuthCredentialStatus.Valid), NotARefusedCredential);
                credentialRepositoryMock.Verify(r => r.Update(It.IsAny<OAuthCredential>()), Times.Never);
                credentialRepositoryMock.Verify(r => r.Save(), Times.Never);
            }
        }

        [Test]
        public async Task EnsureFreshTokenAsync_AStoredRefreshTokenNobodyCanRead_ReachesTheIdentityProviderWithNothingSent()
        {
            using var identityProvider = new RequestCountingHandler();
            ArrangeRefreshThroughARealIdentityProvider(ARefreshTokenTheInstanceCannotRead(), identityProvider);
            var sut = CreateFreshToken(cryptoService: ACryptoServiceHoldingOnlyTheActiveKey());

            await Assert.ThrowsAsync<UnreadableSecretException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            Assert.That(identityProvider.RequestCount, Is.Zero, NothingWentOut);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_AStoredRefreshTokenNobodyCanRead_SaysTheStoredTokenCannotBeReadRatherThanThatTheAuthorisationLapsed()
        {
            using var identityProvider = new RequestCountingHandler();
            ArrangeRefreshThroughARealIdentityProvider(ARefreshTokenTheInstanceCannotRead(), identityProvider);
            var sut = CreateFreshToken(cryptoService: ACryptoServiceHoldingOnlyTheActiveKey());

            var thrown = await Assert.ThrowsAsync<UnreadableSecretException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(thrown!.Message, Does.Contain("cannot be read"));
                Assert.That(thrown.Message, Does.Not.Contain("expired").IgnoreCase);
                Assert.That(thrown.Message, Does.Not.Contain("revoked").IgnoreCase);
                Assert.That(thrown.Message, Does.Not.Contain("reconnect").IgnoreCase);
                Assert.That(thrown.Message, Does.Not.Contain("refresh failed").IgnoreCase);
            }
        }

        [Test]
        public async Task EnsureFreshTokenAsync_AStoredRefreshTokenNobodyCanRead_LeavesTheCredentialAsItWasRatherThanRecordingARefusal()
        {
            using var identityProvider = new RequestCountingHandler();
            var credential = ArrangeRefreshThroughARealIdentityProvider(ARefreshTokenTheInstanceCannotRead(), identityProvider);
            var sut = CreateFreshToken(cryptoService: ACryptoServiceHoldingOnlyTheActiveKey());

            await Assert.ThrowsAsync<UnreadableSecretException>(
                () => sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None));

            Assert.That(credential.Status, Is.EqualTo(OAuthCredentialStatus.Valid), NotARefusedCredential);
            credentialRepositoryMock.Verify(r => r.Update(It.IsAny<OAuthCredential>()), Times.Never);
            credentialRepositoryMock.Verify(r => r.Save(), Times.Never);
        }

        [Test]
        public async Task EnsureFreshTokenAsync_AStoredRefreshTokenThatReads_StillRenewsAgainstTheIdentityProvider()
        {
            using var identityProvider = new RequestCountingHandler();
            var credential = ArrangeRefreshThroughARealIdentityProvider(AStoredValueTheInstanceCanRead("plain-rt-old"), identityProvider);
            var sut = CreateFreshToken(cryptoService: ACryptoServiceHoldingOnlyTheActiveKey());

            var token = await sut.EnsureFreshTokenAsync(ConnectionId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(token, Is.EqualTo(RenewedAccessToken));
                Assert.That(identityProvider.RequestCount, Is.EqualTo(1));
                Assert.That(credential.Status, Is.EqualTo(OAuthCredentialStatus.Valid));
                Assert.That(credential.AccessToken, Is.EqualTo(RenewedAccessToken));
                Assert.That(credential.RefreshToken, Is.EqualTo(RenewedRefreshToken));
            }
            credentialRepositoryMock.Verify(r => r.Save(), Times.Once);
        }

        private OAuthCredential ArrangeRefreshFailureScenario(int credentialId, out OAuthProviderResponseException providerException)
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);

            cryptoServiceMock.Setup(c => c.Decrypt("enc-rt-stale")).Returns("plain-rt-stale");

            var credential = new OAuthCredential
            {
                Id = credentialId,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "enc-at-stale",
                RefreshToken = "enc-rt-stale",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddMinutes(-10),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            providerException = new OAuthProviderResponseException(ProviderKey, 400, "invalid_grant", "Refresh token expired or revoked.");
            providerMock
                .Setup(p => p.RefreshTokenAsync(It.IsAny<OAuthRefreshContext>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(providerException);

            return credential;
        }

        private OAuthCredential ArrangeRefreshThroughARealIdentityProvider(string storedRefreshToken, HttpMessageHandler identityProvider)
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connection.Options.Single(o => o.Key == OAuthWorkTrackingOptionNames.ClientId).Value =
                AStoredValueTheInstanceCanRead(PlaintextClientId);
            connection.Options.Single(o => o.Key == OAuthWorkTrackingOptionNames.ClientSecret).Value =
                AStoredValueTheInstanceCanRead(PlaintextClientSecret);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);

            var httpClientFactory = new Mock<IHttpClientFactory>();
            httpClientFactory
                .Setup(f => f.CreateClient(JiraOAuthProvider.HttpClientName))
                .Returns(() => new HttpClient(identityProvider, disposeHandler: false));

            providerRegistryMock
                .Setup(r => r.GetByKey(ProviderKey))
                .Returns(new JiraOAuthProvider(httpClientFactory.Object, timeProvider, NullLogger<JiraOAuthProvider>.Instance));

            var credential = new OAuthCredential
            {
                Id = 53,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = AStoredValueTheInstanceCanRead("plain-at-old"),
                RefreshToken = storedRefreshToken,
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(1),
                Status = OAuthCredentialStatus.Valid,
                UpdatedAt = timeProvider.GetUtcNow().AddMinutes(-10),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == credential.WorkTrackingSystemConnectionId ? credential : null);

            return credential;
        }

        private static string AStoredValueTheInstanceCanRead(string plainText)
        {
            return SecretEnvelope.Protect(plainText, ActiveKeyId, ActiveKeyMaterial).Format();
        }

        // A well-formed envelope naming a key the ring does not hold cannot be read on any run. Random
        // bytes would not do: garbage clears the padding and printability checks by chance roughly once in
        // a thousand tries, and a test that fails one run in a thousand teaches a reader to ignore it.
        private static string ARefreshTokenTheInstanceCannotRead()
        {
            return SecretEnvelope.Protect("whatever-was-stored-here", OffRingKeyId, OffRingKeyMaterial).Format();
        }

        private static CryptoService ACryptoServiceHoldingOnlyTheActiveKey()
        {
            var ring = new EncryptionKeyRing(new EncryptionKey(ActiveKeyId, ActiveKeyMaterial));

            return new CryptoService(new EncryptionKeyRingHolder(ring), NullLogger<CryptoService>.Instance);
        }

        private sealed class RequestCountingHandler : HttpMessageHandler
        {
            private int requestCount;

            public int RequestCount => Volatile.Read(ref requestCount);

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref requestCount);

                var body = "{"
                    + $"\"access_token\":\"{RenewedAccessToken}\","
                    + $"\"refresh_token\":\"{RenewedRefreshToken}\","
                    + "\"expires_in\":3600,"
                    + "\"token_type\":\"Bearer\""
                    + "}";

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json"),
                });
            }
        }

        private FreshOAuthToken CreateFreshToken(
            OAuthRefreshOptions? refreshOptions = null,
            ILogger<FreshOAuthToken>? logger = null,
            ICryptoService? cryptoService = null)
        {
            return new FreshOAuthToken(
                providerRegistryMock.Object,
                connectionReaderMock.Object,
                credentialRepositoryMock.Object,
                cryptoService ?? cryptoServiceMock.Object,
                timeProvider,
                logger ?? NullLogger<FreshOAuthToken>.Instance,
                refreshOptions ?? OAuthRefreshOptions.Default);
        }
    }
}
