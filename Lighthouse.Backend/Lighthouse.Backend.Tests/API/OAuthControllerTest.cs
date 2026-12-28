using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// What the browser is told when the provider sends it back without a usable code, and which connection is signed out.
    /// </summary>
    [TestFixture]
    public class OAuthControllerTest
    {
        private Mock<IOAuthSignIn> signIn = null!;

        private Mock<IStoredOAuthGrant> storedGrant = null!;

        private OAuthController controller = null!;

        [SetUp]
        public void BuildTheController()
        {
            signIn = new Mock<IOAuthSignIn>();
            storedGrant = new Mock<IStoredOAuthGrant>();
            controller = new OAuthController(signIn.Object, storedGrant.Object, NullLogger<OAuthController>.Instance);
        }

        [Test]
        public async Task A_code_the_provider_refuses_sends_the_popup_to_the_error_page_with_the_reason()
        {
            signIn.Setup(service => service.CompleteAsync("spent-code", "state", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new OAuthProviderResponseException("jira.oauth", 400, "invalid_grant", "The grant has expired."));

            var answer = await ComeBackFromTheProvider(code: "spent-code", error: null);

            Assert.That((answer as RedirectResult)?.Url, Is.EqualTo("/oauth/popup-complete?status=error&reason=invalid_grant"));
        }

        [Test]
        public async Task An_error_instead_of_a_code_sends_the_popup_to_the_error_page_with_the_reason()
        {
            var answer = await ComeBackFromTheProvider(code: null, error: "access_denied");

            Assert.That((answer as RedirectResult)?.Url, Is.EqualTo("/oauth/popup-complete?status=error&reason=access_denied"));
        }

        [Test]
        public async Task Neither_a_code_nor_an_error_is_a_bad_request()
        {
            var answer = await ComeBackFromTheProvider(code: null, error: null);

            Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task Disconnecting_ends_the_sign_in_of_the_connection_that_was_named()
        {
            await controller.Disconnect("jira.oauth", new OAuthDisconnectRequest(42), CancellationToken.None);

            storedGrant.Verify(grant => grant.DisconnectAsync(42, It.IsAny<CancellationToken>()), Times.Once);
        }

        private Task<IActionResult> ComeBackFromTheProvider(string? code, string? error)
            => controller.Callback(code: code, state: "state", error: error, errorDescription: null, CancellationToken.None);
    }
}
