using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth.OAuthScenario;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth
{
    [TestFixture]
    public class OAuthSignInTest
    {
        private const string BaseUrl = "https://lighthouse.example.com";
        private const string ValidStateToken = "valid.state.token";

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
            providerMock = AProvider();
            providerRegistryMock = ARegistryHolding(providerMock.Object);
            connectionReaderMock = new Mock<IConnectionReader>();
            credentialRepositoryMock = new Mock<IOAuthCredentialStore>();
            cryptoServiceMock = ACryptoServiceThatReadsTheStoredClient();
            stateTokenIssuerMock = new Mock<IOAuthStateTokenIssuer>();
            serviceConfigMock = new Mock<IServiceConfig>();
            serviceConfigMock.SetupGet(c => c.BaseUrl).Returns(BaseUrl);
            timeProvider = new FakeTimeProvider(Now);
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

        private OAuthSignIn CreateSignIn(IHttpContextAccessor? httpContextAccessor = null)
        {
            return new OAuthSignIn(
                providerRegistryMock.Object,
                connectionReaderMock.Object,
                cryptoServiceMock.Object,
                stateTokenIssuerMock.Object,
                new OAuthCallbackAddress(serviceConfigMock.Object, httpContextAccessor ?? Mock.Of<IHttpContextAccessor>()),
                new StoredOAuthGrant(credentialRepositoryMock.Object, timeProvider, NullLogger<StoredOAuthGrant>.Instance),
                NullLogger<OAuthSignIn>.Instance);
        }
    }
}
