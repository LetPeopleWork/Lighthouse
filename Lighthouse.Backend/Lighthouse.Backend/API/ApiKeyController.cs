using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/apikeys")]
    [Route("api/latest/apikeys")]
    [ApiController]
    [Authorize]
    public class ApiKeyController(
        IApiKeyManagement apiKeyManagement,
        IRbacAdministrationService rbacAdministrationService) : ControllerBase
    {
        private const string InvalidScopeEntry = "API key scope entry is invalid.";

        /// <summary>
        /// Creates a new API key. The plaintext key is returned only once.
        /// </summary>
        [CheckedInHandler("The new key belongs to the caller and may carry no right the caller lacks; a caller on a restricted key must name a scope within it.")]
        [HttpPost]
        [EnableRateLimiting(RateLimitingConfiguration.ApiKeysPolicy)]
        [ProducesResponseType<ApiKeyCreationResult>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> CreateApiKey([FromBody] CreateApiKeyRequest request, CancellationToken cancellationToken = default)
        {
            if (!ApiKeyWithPermissions.CanBeNamed(request.Name, out var refusal))
            {
                return BadRequest(refusal);
            }

            var stableSubject = GetStableSubject();
            if (string.IsNullOrWhiteSpace(stableSubject))
            {
                return Forbid();
            }

            if (request.Scope?.Any(scopeEntry => scopeEntry is null) == true)
            {
                return BadRequest(InvalidScopeEntry);
            }

            var limits = new List<PermissionRule>();
            foreach (var scopeEntry in request.Scope ?? [])
            {
                limits.Add(await apiKeyManagement.ReadAskedEntryAsync(scopeEntry, cancellationToken));
            }

            var verdict = await RightsOfTheCaller().JudgeAsync(limits, cancellationToken);
            if (verdict == ApiKeyRightsVerdict.InvalidLimit)
            {
                return BadRequest(InvalidScopeEntry);
            }

            if (verdict == ApiKeyRightsVerdict.Broader)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    "Cannot issue API key with broader scope than your own permissions.");
            }

            var userName = User.FindFirst(ClaimTypes.Name)?.Value ?? "unknown";
            var result = await apiKeyManagement.CreateApiKeyAsync(
                request.Name,
                request.Description ?? string.Empty,
                userName,
                stableSubject,
                request.Scope);

            return StatusCode(StatusCodes.Status201Created, result);
        }

        /// <summary>
        /// Returns metadata for the caller's API keys, on a restricted key only for those within its scope. Never includes
        /// the plaintext key or hash.
        /// </summary>
        [CheckedInHandler("Lists only the API keys the caller owns, for a caller on a restricted key only those within its scope, and never a key's plaintext or hash.")]
        [HttpGet]
        [ProducesResponseType<IEnumerable<ApiKeyInfo>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetApiKeys(CancellationToken cancellationToken = default)
        {
            var stableSubject = GetStableSubject();
            if (string.IsNullOrWhiteSpace(stableSubject))
            {
                return Forbid();
            }

            var keys = apiKeyManagement.GetApiKeysByOwnerSubject(stableSubject);
            return Ok(await RightsOfTheCaller().AmongAsync(keys, cancellationToken));
        }

        /// <summary>
        /// Deletes one of the caller's API keys by ID, on a restricted key only one within its scope.
        /// </summary>
        [CheckedInHandler("Deletes only an API key the caller owns, for a caller on a restricted key only one within its scope; any other id answers as if it did not exist.")]
        [HttpDelete("{id}")]
        [EnableRateLimiting(RateLimitingConfiguration.ApiKeysPolicy)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteApiKey(int id, CancellationToken cancellationToken = default)
        {
            var stableSubject = GetStableSubject();
            if (string.IsNullOrWhiteSpace(stableSubject))
            {
                return Forbid();
            }

            if (!await CallerMayDeleteAsync(id, stableSubject, cancellationToken)
                || !await apiKeyManagement.DeleteApiKey(id, stableSubject))
            {
                return NotFound();
            }

            return NoContent();
        }

        private async Task<bool> CallerMayDeleteAsync(int id, string ownerSubject, CancellationToken cancellationToken)
        {
            var rights = RightsOfTheCaller();
            if (await rights.HandlesEveryKeyAsync(cancellationToken))
            {
                return true;
            }

            var askedKey = apiKeyManagement.GetApiKeysByOwnerSubject(ownerSubject).Where(key => key.Id == id);
            return (await rights.AmongAsync(askedKey, cancellationToken)).Any();
        }

        private CallerApiKeyRights RightsOfTheCaller() => new(User, rbacAdministrationService);

        private string? GetStableSubject()
        {
            return User.FindFirst("sub")?.Value
                ?? User.FindFirst("oid")?.Value;
        }
    }
}
