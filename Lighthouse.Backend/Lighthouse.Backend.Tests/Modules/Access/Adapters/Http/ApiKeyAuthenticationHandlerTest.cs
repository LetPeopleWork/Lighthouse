using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.Text.Encodings.Web;

namespace Lighthouse.Backend.Tests.Modules.Access.Adapters.Http
{
    public class ApiKeyAuthenticationHandlerTest
    {
        private Mock<IApiKeyService> apiKeyServiceMock;
        private Mock<IOptionsMonitor<AuthenticationSchemeOptions>> optionsMock;
        private Mock<ILoggerFactory> loggerFactoryMock;
        private DefaultHttpContext httpContext;

        private const string SchemeName = "ApiKey";

        [SetUp]
        public void Setup()
        {
            apiKeyServiceMock = new Mock<IApiKeyService>();
            optionsMock = new Mock<IOptionsMonitor<AuthenticationSchemeOptions>>();
            loggerFactoryMock = new Mock<ILoggerFactory>();

            optionsMock.Setup(x => x.Get(It.IsAny<string>()))
                .Returns(new AuthenticationSchemeOptions());

            loggerFactoryMock.Setup(x => x.CreateLogger(It.IsAny<string>()))
                .Returns(Mock.Of<ILogger>());

            httpContext = new DefaultHttpContext();
        }

        [Test]
        public async Task HandleAuthenticateAsync_NoApiKeyHeader_ReturnsNoResult()
        {
            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            Assert.That(result.None, Is.True);
        }

        [Test]
        public async Task HandleAuthenticateAsync_EmptyApiKeyHeader_ReturnsFail()
        {
            httpContext.Request.Headers["X-Api-Key"] = "";
            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            Assert.That(result.Failure, Is.Not.Null);
        }

        [Test]
        public async Task HandleAuthenticateAsync_InvalidApiKey_ReturnsFail()
        {
            httpContext.Request.Headers["X-Api-Key"] = "invalid-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("invalid-key"))
                .ReturnsAsync(new ApiKeyValidationResult { IsValid = false });

            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            Assert.That(result.Failure, Is.Not.Null);
        }

        [Test]
        public async Task HandleAuthenticateAsync_ValidApiKey_ReturnsSuccess()
        {
            httpContext.Request.Headers["X-Api-Key"] = "valid-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("valid-key"))
                .ReturnsAsync(new ApiKeyValidationResult
                {
                    IsValid = true,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                });

            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            Assert.That(result.Succeeded, Is.True);
        }

        [Test]
        public async Task HandleAuthenticateAsync_ValidApiKey_PrincipalHasApiKeyAuthMethodClaim()
        {
            httpContext.Request.Headers["X-Api-Key"] = "valid-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("valid-key"))
                .ReturnsAsync(new ApiKeyValidationResult
                {
                    IsValid = true,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                });

            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            var authMethodClaim = result.Principal?.FindFirst("auth_method")?.Value;
            Assert.That(authMethodClaim, Is.EqualTo("api-key"));
        }

        [Test]
        public async Task HandleAuthenticateAsync_ValidApiKey_PrincipalHasApiKeyUserName()
        {
            httpContext.Request.Headers["X-Api-Key"] = "valid-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("valid-key"))
                .ReturnsAsync(new ApiKeyValidationResult
                {
                    IsValid = true,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                });

            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            Assert.That(result.Principal?.Identity?.Name, Is.EqualTo("api-key-user"));
        }

        [Test]
        public async Task HandleAuthenticateAsync_ResolvedOwner_AddsStableSubjectClaim()
        {
            httpContext.Request.Headers["X-Api-Key"] = "valid-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("valid-key"))
                .ReturnsAsync(new ApiKeyValidationResult
                {
                    IsValid = true,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Resolved,
                    OwnerSubject = "owner-subject",
                    OwnerDisplayName = "Owner User",
                });

            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            var subjectClaim = result.Principal?.FindFirst("sub")?.Value;
            Assert.That(subjectClaim, Is.EqualTo("owner-subject"));
        }

        [Test]
        public async Task HandleAuthenticateAsync_UnlinkedOwner_DoesNotAddStableSubjectClaim()
        {
            httpContext.Request.Headers["X-Api-Key"] = "valid-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("valid-key"))
                .ReturnsAsync(new ApiKeyValidationResult
                {
                    IsValid = true,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                });

            var handler = await CreateAndInitializeHandler();

            var result = await handler.AuthenticateAsync();

            var subjectClaim = result.Principal?.FindFirst("sub");
            Assert.That(subjectClaim, Is.Null);
        }

        [Test]
        public async Task HandleChallengeAsync_Sets401StatusCode()
        {
            var handler = await CreateAndInitializeHandler();

            await handler.ChallengeAsync(new AuthenticationProperties());

            Assert.That(httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status401Unauthorized));
        }

        [Test]
        public async Task HandleAuthenticateAsync_ValidKey_CallsValidateOnService()
        {
            httpContext.Request.Headers["X-Api-Key"] = "some-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("some-key"))
                .ReturnsAsync(new ApiKeyValidationResult
                {
                    IsValid = true,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                });

            var handler = await CreateAndInitializeHandler();
            await handler.AuthenticateAsync();

            apiKeyServiceMock.Verify(x => x.ValidateApiKeyWithOwnerAsync("some-key"), Times.Once);
        }

        [TestCase(60000, "60")]
        [TestCase(59001, "60")]
        [TestCase(100, "1")]
        public async Task HandleRequestAsync_TooManyAttempts_Answers429WithTheWaitInWholeSecondsAndEndsTheRequest(int waitInMilliseconds, string retryAfter)
        {
            GivenTheKeyIsToldToWait(TimeSpan.FromMilliseconds(waitInMilliseconds));
            var handler = await CreateAndInitializeHandler();

            var ended = await AskBeforeAnythingElse(handler);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ended, Is.True, "WHAT: a request beyond the limit was let through. WHY: a route open to everyone would answer it, and elsewhere the browser sign-in answers 401. HOW: end the request in the handler.");
                Assert.That(httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status429TooManyRequests), "WHAT: the request was not answered as too many attempts. WHY: a script must tell this from a wrong key. HOW: write 429.");
                Assert.That(httpContext.Response.Headers.RetryAfter.ToString(), Is.EqualTo(retryAfter), "WHAT: the wait is not given in whole seconds, rounded up. WHY: a script that waits less is refused again. HOW: set Retry-After to the wait rounded up.");
            }
        }

        [TestCase(null)]
        [TestCase("some-key")]
        public async Task HandleRequestAsync_NoTooManyAttempts_LetsTheRequestGoOn(string? apiKey)
        {
            if (apiKey is not null)
            {
                httpContext.Request.Headers["X-Api-Key"] = apiKey;
                apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync(apiKey))
                    .ReturnsAsync(new ApiKeyValidationResult { IsValid = false });
            }

            var handler = await CreateAndInitializeHandler();

            var ended = await AskBeforeAnythingElse(handler);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ended, Is.False, "WHAT: the handler ended a request that is not over the limit. WHY: open routes would stop answering. HOW: end only a request that is told to wait.");
                Assert.That(httpContext.Response.StatusCode, Is.EqualTo(StatusCodes.Status200OK), "WHAT: the handler already set a status. WHY: what answers the request decides it. HOW: write nothing unless the request is told to wait.");
            }
        }

        [Test]
        public async Task HandleRequestAsync_ThenAuthenticate_ChecksTheKeyOnlyOnce()
        {
            httpContext.Request.Headers["X-Api-Key"] = "some-key";
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync("some-key"))
                .ReturnsAsync(new ApiKeyValidationResult { IsValid = true });
            var handler = await CreateAndInitializeHandler();

            await AskBeforeAnythingElse(handler);
            await handler.AuthenticateAsync();

            apiKeyServiceMock.Verify(x => x.ValidateApiKeyWithOwnerAsync("some-key"), Times.Once);
        }

        [Test]
        public async Task HandleRequestAsync_TooManyAttempts_WarnsWithoutTheKey()
        {
            var logger = new Mock<ILogger>();
            logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
            loggerFactoryMock.Setup(x => x.CreateLogger(It.IsAny<string>())).Returns(logger.Object);
            var key = new string('k', 43);
            GivenTheKeyIsToldToWait(TimeSpan.FromSeconds(30), key);
            var handler = await CreateAndInitializeHandler();

            await AskBeforeAnythingElse(handler);

            var written = logger.Invocations.Where(call => call.Method.Name == nameof(ILogger.Log))
                .Select(call => (Level: (LogLevel)call.Arguments[0]!, Text: call.Arguments[2].ToString()!))
                .ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(written.Select(line => line.Level), Does.Contain(LogLevel.Warning), "WHAT: nothing warned that a request met the limit. WHY: an administrator could not see that the limit is at work. HOW: log a warning.");
                Assert.That(written.Select(line => line.Text), Has.None.Contains(key), "WHAT: the key is in the log. WHY: whoever reads the log could use it. HOW: log the request, never the key.");
            }
        }

        private void GivenTheKeyIsToldToWait(TimeSpan wait, string key = "some-key")
        {
            var tooMany = typeof(ApiKeyValidationResult).GetMethod("TooManyAttempts");
            Assert.That(tooMany, Is.Not.Null, "WHAT: the key check has no answer for too many attempts. WHY: a caller beyond the limit cannot be told to wait. HOW: add ApiKeyValidationResult.TooManyAttempts(TimeSpan wait).");

            httpContext.Request.Headers["X-Api-Key"] = key;
            apiKeyServiceMock.Setup(x => x.ValidateApiKeyWithOwnerAsync(key))
                .ReturnsAsync((ApiKeyValidationResult)tooMany!.Invoke(null, [wait])!);
        }

        private static async Task<bool> AskBeforeAnythingElse(ApiKeyAuthenticationHandler handler)
        {
            var requestHandler = (object)handler as IAuthenticationRequestHandler;
            Assert.That(requestHandler, Is.Not.Null, "WHAT: the key handler is not asked before the request is handled. WHY: it cannot answer 429 itself. HOW: implement IAuthenticationRequestHandler.");
            return await requestHandler!.HandleRequestAsync();
        }

        private async Task<ApiKeyAuthenticationHandler> CreateAndInitializeHandler()
        {
            var handler = new ApiKeyAuthenticationHandler(
                optionsMock.Object,
                loggerFactoryMock.Object,
                UrlEncoder.Default,
                apiKeyServiceMock.Object);

            var scheme = new AuthenticationScheme(SchemeName, null, typeof(ApiKeyAuthenticationHandler));
            await handler.InitializeAsync(scheme, httpContext);

            return handler;
        }
    }
}
