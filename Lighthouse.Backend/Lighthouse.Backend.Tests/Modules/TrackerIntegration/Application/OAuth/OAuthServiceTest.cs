using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Microsoft.Extensions.Time.Testing;
using Moq;
using System.Net;
using System.Text;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth
{
    [TestFixture]
    public class OAuthServiceTest
    {
        private const int ConnectionId = 42;
        private const string ProviderKey = "jira.oauth";
        private const string EncryptedClientId = "enc-client-id";
        private const string EncryptedClientSecret = "enc-client-secret";
        private const string PlaintextClientId = "client-id-123";
        private const string PlaintextClientSecret = "client-secret-xyz";
        private const string BaseUrl = "https://lighthouse.example.com";
        private const string ValidStateToken = "valid.state.token";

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

        private static readonly string[] DefaultProviderScopes = ["read:jira-work"];

        private Mock<IOAuthProviderRegistry> providerRegistryMock = null!;
        private Mock<IOAuthProvider> providerMock = null!;
        private Mock<IConnectionReader> connectionReaderMock = null!;
        private Mock<IOAuthCredentialStore> credentialRepositoryMock = null!;
        private Mock<ICryptoService> cryptoServiceMock = null!;
        private Mock<IOAuthStateTokenIssuer> stateTokenIssuerMock = null!;
        private Mock<IServiceConfig> serviceConfigMock = null!;
        private FakeTimeProvider timeProvider = null!;

        [SetUp]
        public void SetUp()
        {
            providerRegistryMock = new Mock<IOAuthProviderRegistry>();
            providerMock = new Mock<IOAuthProvider>();
            providerMock.SetupGet(p => p.ProviderKey).Returns(ProviderKey);
            providerMock.Setup(p => p.ScopesFor(It.IsAny<WorkItemRights>())).Returns(DefaultProviderScopes);
            providerRegistryMock.Setup(r => r.GetByKey(ProviderKey)).Returns(providerMock.Object);

            connectionReaderMock = new Mock<IConnectionReader>();
            credentialRepositoryMock = new Mock<IOAuthCredentialStore>();

            cryptoServiceMock = new Mock<ICryptoService>();
            cryptoServiceMock.Setup(c => c.Decrypt(EncryptedClientId)).Returns(PlaintextClientId);
            cryptoServiceMock.Setup(c => c.Decrypt(EncryptedClientSecret)).Returns(PlaintextClientSecret);

            stateTokenIssuerMock = new Mock<IOAuthStateTokenIssuer>();
            serviceConfigMock = new Mock<IServiceConfig>();
            serviceConfigMock.SetupGet(c => c.BaseUrl).Returns(BaseUrl);

            timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 5, 14, 12, 0, 0, TimeSpan.Zero));
        }

        [Test]
        public async Task InitiateAsync_ResolvesProviderAndReturnsAuthorizationUrlBuiltFromFlowContext()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);
            stateTokenIssuerMock.Setup(i => i.Issue(ConnectionId, ProviderKey)).Returns(ValidStateToken);

            OAuthFlowContext? capturedContext = null;
            var expectedAuthorizationUrl = new Uri("https://auth.atlassian.com/authorize?client_id=client-id-123");
            providerMock
                .Setup(p => p.BuildAuthorizationUrl(It.IsAny<OAuthFlowContext>()))
                .Callback<OAuthFlowContext>(ctx => capturedContext = ctx)
                .Returns(expectedAuthorizationUrl);

            var sut = CreateSignIn();

            var authorizationUrl = await sut.InitiateAsync(ConnectionId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(authorizationUrl, Is.EqualTo(expectedAuthorizationUrl));
                Assert.That(capturedContext, Is.Not.Null);
                Assert.That(capturedContext!.ConnectionId, Is.EqualTo(ConnectionId));
                Assert.That(capturedContext.ProviderKey, Is.EqualTo(ProviderKey));
                Assert.That(capturedContext.ClientId, Is.EqualTo(PlaintextClientId));
                Assert.That(capturedContext.ClientSecret, Is.EqualTo(PlaintextClientSecret));
                Assert.That(capturedContext.RedirectUri, Is.EqualTo(new Uri($"{BaseUrl}/api/oauth/callback")));
                Assert.That(capturedContext.State, Is.EqualTo(ValidStateToken));
                Assert.That(capturedContext.TenantId, Is.Null);
            }
        }

        [Test]
        public async Task InitiateAsync_WhenTenantIdOptionPresent_PassesPlainTextTenantIdInFlowContext()
        {
            const string tenantId = "1f3d4c2b-0e7a-4d6f-9b8a-2c5e7f9a1b3d";
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = OAuthWorkTrackingOptionNames.TenantId,
                Value = tenantId,
                IsSecret = false,
            });
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);
            stateTokenIssuerMock.Setup(i => i.Issue(ConnectionId, ProviderKey)).Returns(ValidStateToken);

            OAuthFlowContext? capturedContext = null;
            providerMock
                .Setup(p => p.BuildAuthorizationUrl(It.IsAny<OAuthFlowContext>()))
                .Callback<OAuthFlowContext>(ctx => capturedContext = ctx)
                .Returns(new Uri("https://login.microsoftonline.com/"));

            var sut = CreateSignIn();

            await sut.InitiateAsync(ConnectionId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(capturedContext, Is.Not.Null);
                Assert.That(capturedContext!.TenantId, Is.EqualTo(tenantId));
            }
            cryptoServiceMock.Verify(c => c.Decrypt(tenantId), Times.Never);
        }

        [Test]
        public async Task InitiateAsync_BaseUrlUnset_DerivesCallbackFromIncomingRequest()
        {
            serviceConfigMock.SetupGet(c => c.BaseUrl).Returns(string.Empty);

            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);
            stateTokenIssuerMock.Setup(i => i.Issue(ConnectionId, ProviderKey)).Returns(ValidStateToken);

            OAuthFlowContext? capturedContext = null;
            providerMock
                .Setup(p => p.BuildAuthorizationUrl(It.IsAny<OAuthFlowContext>()))
                .Callback<OAuthFlowContext>(ctx => capturedContext = ctx)
                .Returns(new Uri("https://auth.atlassian.com/authorize"));

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Scheme = "http";
            httpContext.Request.Host = new HostString("dev.example", 5169);
            var accessorMock = new Mock<IHttpContextAccessor>();
            accessorMock.SetupGet(a => a.HttpContext).Returns(httpContext);

            var sut = CreateSignIn(accessorMock.Object);

            await sut.InitiateAsync(ConnectionId, CancellationToken.None);

            Assert.That(
                capturedContext!.RedirectUri,
                Is.EqualTo(new Uri("http://dev.example:5169/api/oauth/callback")));
        }

        [Test]
        public async Task InitiateAsync_ConnectionNotFound_ThrowsArgumentException()
        {
            connectionReaderMock.Setup(r => r.Find(99)).Returns((WorkTrackingSystemConnection?)null);
            var sut = CreateSignIn();

            var ex = await Assert.ThrowsAsync<ArgumentException>(
                () => sut.InitiateAsync(99, CancellationToken.None));

            Assert.That(ex!.Message, Does.Contain("99"));
        }

        [Test]
        public async Task InitiateAsync_ProviderNotRegistered_PropagatesOAuthProviderNotFoundException()
        {
            const string unknownProviderKey = "nonexistent.oauth";
            var connection = CreateOAuthConnection(ConnectionId, unknownProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);
            providerRegistryMock
                .Setup(r => r.GetByKey(unknownProviderKey))
                .Throws(new OAuthProviderNotFoundException($"No IOAuthProvider for key '{unknownProviderKey}'."));

            var sut = CreateSignIn();

            await Assert.ThrowsAsync<OAuthProviderNotFoundException>(
                () => sut.InitiateAsync(ConnectionId, CancellationToken.None));
        }

        [Test]
        public async Task CompleteAsync_VerifiesStateExchangesCodeAndPersistsCredential()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);
            stateTokenIssuerMock
                .Setup(i => i.Verify(ValidStateToken))
                .Returns(new OAuthStateClaims
                {
                    ConnectionId = ConnectionId,
                    ProviderKey = ProviderKey,
                    Nonce = "nonce",
                    ExpiresAt = timeProvider.GetUtcNow().AddMinutes(10),
                });
            var expiresAt = timeProvider.GetUtcNow().AddHours(1);
            var tokens = new OAuthTokens("at", "rt", expiresAt);
            providerMock
                .Setup(p => p.ExchangeCodeAsync("auth-code-123", It.IsAny<OAuthFlowContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(tokens);

            OAuthCredential? persistedCredential = null;
            credentialRepositoryMock
                .Setup(r => r.Add(It.IsAny<OAuthCredential>()))
                .Callback<OAuthCredential>(c => persistedCredential = c);

            var sut = CreateSignIn();

            var result = await sut.CompleteAsync("auth-code-123", ValidStateToken, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ConnectionId, Is.EqualTo(ConnectionId));
                Assert.That(result.Status, Is.EqualTo(OAuthCredentialStatus.Valid));
                Assert.That(result.ErrorMessage, Is.Null);
                Assert.That(persistedCredential, Is.Not.Null);
                Assert.That(persistedCredential!.WorkTrackingSystemConnectionId, Is.EqualTo(ConnectionId));
                Assert.That(persistedCredential.AccessToken, Is.EqualTo("at"));
                Assert.That(persistedCredential.RefreshToken, Is.EqualTo("rt"));
                Assert.That(persistedCredential.ExpiresAt, Is.EqualTo(expiresAt));
                Assert.That(persistedCredential.Status, Is.EqualTo(OAuthCredentialStatus.Valid));
                Assert.That(persistedCredential.UpdatedAt, Is.EqualTo(timeProvider.GetUtcNow()));
            }
            credentialRepositoryMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task CompleteAsync_ExistingCredentialForConnection_UpdatesInPlaceAndDoesNotAdd()
        {
            var connection = CreateOAuthConnection(ConnectionId, ProviderKey);
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(connection);
            stateTokenIssuerMock
                .Setup(i => i.Verify(ValidStateToken))
                .Returns(new OAuthStateClaims
                {
                    ConnectionId = ConnectionId,
                    ProviderKey = ProviderKey,
                    Nonce = "nonce",
                    ExpiresAt = timeProvider.GetUtcNow().AddMinutes(10),
                });
            var existing = new OAuthCredential
            {
                Id = 99,
                WorkTrackingSystemConnectionId = ConnectionId,
                AccessToken = "old-at",
                RefreshToken = "old-rt",
                ExpiresAt = timeProvider.GetUtcNow().AddMinutes(-10),
                Status = OAuthCredentialStatus.Disconnected,
                UpdatedAt = timeProvider.GetUtcNow().AddDays(-1),
            };
            credentialRepositoryMock
                .Setup(r => r.FindForConnection(It.IsAny<int>()))
                .Returns<int>(connectionId => connectionId == existing.WorkTrackingSystemConnectionId ? existing : null);
            var newExpiresAt = timeProvider.GetUtcNow().AddHours(1);
            providerMock
                .Setup(p => p.ExchangeCodeAsync("auth-code-456", It.IsAny<OAuthFlowContext>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OAuthTokens("new-at", "new-rt", newExpiresAt));

            var sut = CreateSignIn();

            var result = await sut.CompleteAsync("auth-code-456", ValidStateToken, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(OAuthCredentialStatus.Valid));
                Assert.That(existing.AccessToken, Is.EqualTo("new-at"));
                Assert.That(existing.RefreshToken, Is.EqualTo("new-rt"));
                Assert.That(existing.ExpiresAt, Is.EqualTo(newExpiresAt));
                Assert.That(existing.Status, Is.EqualTo(OAuthCredentialStatus.Valid));
                Assert.That(existing.UpdatedAt, Is.EqualTo(timeProvider.GetUtcNow()));
            }
            credentialRepositoryMock.Verify(r => r.Update(existing), Times.Once);
            credentialRepositoryMock.Verify(r => r.Add(It.IsAny<OAuthCredential>()), Times.Never);
            credentialRepositoryMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task CompleteAsync_InvalidStateToken_PropagatesAndDoesNotPersistCredential()
        {
            stateTokenIssuerMock
                .Setup(i => i.Verify("tampered"))
                .Throws(new OAuthStateTokenInvalidException("HMAC mismatch."));
            var sut = CreateSignIn();

            await Assert.ThrowsAsync<OAuthStateTokenInvalidException>(
                () => sut.CompleteAsync("auth-code-123", "tampered", CancellationToken.None));

            credentialRepositoryMock.Verify(r => r.Add(It.IsAny<OAuthCredential>()), Times.Never);
            credentialRepositoryMock.Verify(r => r.Update(It.IsAny<OAuthCredential>()), Times.Never);
            credentialRepositoryMock.Verify(r => r.Save(), Times.Never);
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
        public async Task InitiateAsync_BaseUrlUnsetAndNoHttpContext_ThrowsInvalidOperation()
        {
            serviceConfigMock.SetupGet(c => c.BaseUrl).Returns(string.Empty);
            ArrangeInitiableConnection();
            var accessorMock = new Mock<IHttpContextAccessor>();
            accessorMock.SetupGet(a => a.HttpContext).Returns((HttpContext?)null);

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateSignIn(accessorMock.Object).InitiateAsync(ConnectionId, CancellationToken.None));

            Assert.That(thrown!.Message, Does.Contain("Lighthouse:BaseUrl"));
        }

        [Test]
        public async Task InitiateAsync_BaseUrlUnsetAndRequestWithoutHost_ThrowsInvalidOperation()
        {
            serviceConfigMock.SetupGet(c => c.BaseUrl).Returns(string.Empty);
            ArrangeInitiableConnection();
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Scheme = "http";
            var accessorMock = new Mock<IHttpContextAccessor>();
            accessorMock.SetupGet(a => a.HttpContext).Returns(httpContext);

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateSignIn(accessorMock.Object).InitiateAsync(ConnectionId, CancellationToken.None));

            Assert.That(thrown!.Message, Does.Contain("Lighthouse:BaseUrl"));
        }

        private void ArrangeInitiableConnection()
        {
            connectionReaderMock.Setup(r => r.Find(ConnectionId)).Returns(CreateOAuthConnection(ConnectionId, ProviderKey));
            stateTokenIssuerMock.Setup(i => i.Issue(ConnectionId, ProviderKey)).Returns(ValidStateToken);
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

        private OAuthSignIn CreateSignIn(IHttpContextAccessor? httpContextAccessor = null)
        {
            return new OAuthSignIn(
                providerRegistryMock.Object,
                connectionReaderMock.Object,
                cryptoServiceMock.Object,
                stateTokenIssuerMock.Object,
                new OAuthCallbackAddress(serviceConfigMock.Object, httpContextAccessor ?? Mock.Of<IHttpContextAccessor>()),
                CreateStoredGrant(),
                NullLogger<OAuthSignIn>.Instance);
        }

        private StoredOAuthGrant CreateStoredGrant()
        {
            return new StoredOAuthGrant(credentialRepositoryMock.Object, timeProvider, NullLogger<StoredOAuthGrant>.Instance);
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

        private static WorkTrackingSystemConnection CreateOAuthConnection(int id, string authenticationMethodKey)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Id = id,
                Name = "OAuth Connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = authenticationMethodKey,
            };
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = OAuthWorkTrackingOptionNames.ClientId,
                Value = EncryptedClientId,
                IsSecret = false,
            });
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = OAuthWorkTrackingOptionNames.ClientSecret,
                Value = EncryptedClientSecret,
                IsSecret = true,
            });
            return connection;
        }
    }
}
