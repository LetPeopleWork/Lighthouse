using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    /// <summary>A group has one role on one scope only once.</summary>
    public sealed class GroupRuleUniquenessPolicy(IEnumerable<PermissionRule> rulesOfTheGroup)
    {
        private readonly HashSet<PermissionRule> rules = [.. rulesOfTheGroup];

        public RbacOperationResult Adding(PermissionRule rule)
        {
            return rules.Contains(rule)
                ? RbacOperationResult.Failure(RbacOperationErrorCodes.DuplicateGroupMapping, "This group already has this role here.")
                : RbacOperationResult.Success();
        }

        /// <summary>A rule keeps its own role even where the same rule is stored twice.</summary>
        public RbacOperationResult Changing(PermissionRule rule, UserRole newRole)
        {
            return newRole == rule.Role ? RbacOperationResult.Success() : Adding(rule with { Role = newRole });
        }
    }
}
