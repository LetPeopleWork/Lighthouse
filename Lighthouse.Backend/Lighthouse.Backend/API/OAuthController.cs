using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API
{
    [Route("api/oauth")]
    [ApiController]
#pragma warning disable S6960 // Starting, completing and ending a sign-in are one flow under one route, and the callback address is registered with the providers; the rule reads the two ports as two jobs.
    public class OAuthController(IOAuthSignIn signIn, IStoredOAuthGrant storedGrant, ILogger<OAuthController> logger) : ControllerBase
#pragma warning restore S6960
    {
        private readonly IOAuthSignIn signIn = signIn ?? throw new ArgumentNullException(nameof(signIn));
        private readonly IStoredOAuthGrant storedGrant = storedGrant ?? throw new ArgumentNullException(nameof(storedGrant));
        private readonly ILogger<OAuthController> logger = logger ?? throw new ArgumentNullException(nameof(logger));

        [HttpPost("{providerKey}/connect")]
        [ReplacedByGraphQl]
        [Authorize]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Connect(string providerKey, [FromBody] OAuthConnectRequest request, CancellationToken cancellationToken)
        {
            var authorizationUrl = await signIn.InitiateAsync(request.ConnectionId, cancellationToken);
            return Ok(new { authorizationUrl = authorizationUrl.ToString() });
        }

        [HttpGet("callback")]
        [AllowAnonymous]
        public async Task<IActionResult> Callback(
            [FromQuery] string? code,
            [FromQuery] string? state,
            [FromQuery] string? error,
            [FromQuery(Name = "error_description")] string? errorDescription,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(code))
            {
                if (!string.IsNullOrEmpty(error))
                {
                    logger.LogWarning(
                        "oauth.callback.idp_error {Error} {ErrorDescription}",
                        error,
                        errorDescription ?? "(no description)");
                    return Redirect($"/oauth/popup-complete?status=error&reason={Uri.EscapeDataString(error)}");
                }

                return BadRequest(new { error = "missing_code", message = "OAuth callback received without a code or error parameter." });
            }

            try
            {
                var result = await signIn.CompleteAsync(code, state ?? string.Empty, cancellationToken);
                return Redirect($"/oauth/popup-complete?status=success&connectionId={result.ConnectionId}");
            }
            catch (OAuthStateTokenInvalidException ex)
            {
                logger.LogWarning(ex, "oauth.callback.invalid_state");
                return BadRequest(new { error = "invalid state", message = "The OAuth state token is invalid or has expired." });
            }
            catch (OAuthStateTokenExpiredException ex)
            {
                logger.LogWarning(ex, "oauth.callback.invalid_state");
                return BadRequest(new { error = "invalid state", message = "The OAuth state token is invalid or has expired." });
            }
            catch (OAuthProviderResponseException ex)
            {
                logger.LogWarning(ex, "oauth.flow.failed {ProviderKey} {IdpErrorCode}", ex.ProviderKey, ex.IdpErrorCode);
                return Redirect($"/oauth/popup-complete?status=error&reason={Uri.EscapeDataString(ex.IdpErrorCode)}");
            }
        }

        [HttpPost("{providerKey}/disconnect")]
        [ReplacedByGraphQl]
        [Authorize]
        [LicenseGuard(RequirePremium = true)]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<IActionResult> Disconnect(string providerKey, [FromBody] OAuthDisconnectRequest request, CancellationToken cancellationToken)
        {
            await storedGrant.DisconnectAsync(request.ConnectionId, cancellationToken);
            return NoContent();
        }
    }

    public record OAuthConnectRequest([property: JsonRequired] int ConnectionId);

    public record OAuthDisconnectRequest([property: JsonRequired] int ConnectionId);
}
