using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Encodings.Web;

namespace Lighthouse.Backend.Modules.Access.Adapters.Http
{
    public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>, IAuthenticationRequestHandler
    {
        public const string ApiKeyIdClaimType = ApiKeyPrincipalFactory.ApiKeyIdClaimType;
        public const string ApiKeyHeaderName = "X-Api-Key";
        private readonly IApiKeyService apiKeyService;
        private TimeSpan? retryAfter;

        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IApiKeyService apiKeyService)
            : base(options, logger, encoder)
        {
            this.apiKeyService = apiKeyService;
        }

        // Answered here, before any route: a challenge goes to the browser sign-in, which would answer 401, and a route open
        // to everyone would not challenge at all.
        async Task<bool> IAuthenticationRequestHandler.HandleRequestAsync()
        {
            if (!Request.Headers.ContainsKey(ApiKeyHeaderName))
            {
                return false;
            }

            await AuthenticateAsync();
            if (retryAfter is not { } wait)
            {
                return false;
            }

            Logger.LogWarning("Too many slow API key checks, request told to wait. CorrelationId={CorrelationId}", Context.TraceIdentifier);
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            Response.Headers.RetryAfter = ((long)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return true;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var correlationId = Request.HttpContext.TraceIdentifier;

            if (!Request.Headers.TryGetValue(ApiKeyHeaderName, out var apiKeyValues))
            {
                return AuthenticateResult.NoResult();
            }

            var apiKey = apiKeyValues.ToString();
            if (string.IsNullOrEmpty(apiKey))
            {
                Logger.LogWarning("API key header present but empty. CorrelationId={CorrelationId}", correlationId);
                return AuthenticateResult.Fail("Empty API key.");
            }

            var validationResult = await apiKeyService.ValidateApiKeyWithOwnerAsync(apiKey);
            if (validationResult.RetryAfter is not null)
            {
                retryAfter = validationResult.RetryAfter;
                return AuthenticateResult.Fail("Too many attempts.");
            }

            if (!validationResult.IsValid)
            {
                Logger.LogWarning("API key authentication failed: invalid or unknown key. CorrelationId={CorrelationId}", correlationId);
                return AuthenticateResult.Fail("Invalid or unknown API key.");
            }

            if (validationResult.OwnerResolutionState == ApiKeyOwnerResolutionState.Resolved
                && !string.IsNullOrWhiteSpace(validationResult.OwnerSubject))
            {
                Logger.LogDebug(
                    "API key {KeyId} authenticated with resolved owner. CorrelationId={CorrelationId}",
                    validationResult.ApiKeyId,
                    correlationId);
            }
            else
            {
                Logger.LogWarning(
                    "API key {KeyId} authenticated but owner is unlinked. No stable-subject claim will be emitted. CorrelationId={CorrelationId}",
                    validationResult.ApiKeyId,
                    correlationId);
            }

            var principal = ApiKeyPrincipalFactory.Create(validationResult, Scheme.Name);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
    }
}
