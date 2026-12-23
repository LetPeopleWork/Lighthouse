using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using System.Security.Claims;

namespace Lighthouse.Backend.Modules.Access.Application
{
    /// <summary>
    /// Which API keys one caller may create, list and delete. A limited key handles only keys whose limits it could give
    /// out itself, and never a key without limits, since that one carries all of its owner's rights. Make a new one for
    /// each request: it remembers the answers, because a person can own many keys with the same limits.
    /// </summary>
    public sealed class CallerApiKeyRights(ClaimsPrincipal caller, IRbacAdministrationService rbacAdministrationService)
    {
        private readonly Dictionary<(RbacGuardRequirement Requirement, int? UnitNumber), bool> canGiveOut = [];

        private bool? isLimited;

        public async Task<ApiKeyRightsVerdict> JudgeAsync(IReadOnlyList<PermissionRule> limits, CancellationToken cancellationToken)
        {
            if (limits.Count == 0)
            {
                return await HandlesEveryKeyAsync(cancellationToken) ? ApiKeyRightsVerdict.WithinRights : ApiKeyRightsVerdict.Broader;
            }

            foreach (var limit in limits)
            {
                if (!RoleInScope.TryForApiKeyEntry(limit, out var roleInScope))
                {
                    return ApiKeyRightsVerdict.InvalidLimit;
                }

                if (!await CanGiveOutAsync(roleInScope, cancellationToken))
                {
                    return ApiKeyRightsVerdict.Broader;
                }
            }

            return ApiKeyRightsVerdict.WithinRights;
        }

        /// <summary>A person's own sign-in and a key without limits list and delete every key of the owner.</summary>
        public async Task<bool> HandlesEveryKeyAsync(CancellationToken cancellationToken)
        {
            isLimited ??= await rbacAdministrationService.IsRestrictedApiKeyAsync(caller, cancellationToken);
            return !isLimited.Value;
        }

        /// <summary>Those of the owner's keys the caller may list and delete.</summary>
        public async Task<IEnumerable<ApiKeyInfo>> AmongAsync(IEnumerable<ApiKeyInfo> ownersKeys, CancellationToken cancellationToken)
        {
            if (await HandlesEveryKeyAsync(cancellationToken))
            {
                return ownersKeys;
            }

            var withinRights = new List<ApiKeyInfo>();
            foreach (var key in ownersKeys)
            {
                if (await JudgeAsync([.. key.Scopes.Select(limit => limit.ReadRule())], cancellationToken) == ApiKeyRightsVerdict.WithinRights)
                {
                    withinRights.Add(key);
                }
            }

            return withinRights;
        }

        private async Task<bool> CanGiveOutAsync(RoleInScope roleInScope, CancellationToken cancellationToken)
        {
            var question = (roleInScope.RequiredToGive, roleInScope.UnitNumber);
            if (!canGiveOut.TryGetValue(question, out var answer))
            {
                answer = await rbacAdministrationService.CanSatisfyRequirementAsync(caller, roleInScope.RequiredToGive, roleInScope.UnitNumber, cancellationToken);
                canGiveOut.Add(question, answer);
            }

            return answer;
        }
    }
}
