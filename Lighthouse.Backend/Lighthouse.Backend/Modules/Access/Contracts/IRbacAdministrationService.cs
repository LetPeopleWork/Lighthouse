using Lighthouse.Backend.Models.Authorization;
using System.Security.Claims;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    public interface IRbacAdministrationService
    {
        Task<RbacStatus> GetStatusAsync(CancellationToken cancellationToken = default);

        Task<bool> IsRbacEnforcedAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RbacUserSummary>> GetUsersAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<int>> GetReadableTeamIdsAsync(
            ClaimsPrincipal principal,
            IEnumerable<int> teamIds,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<int>> GetReadableUpperUnitIdsAsync(
            ClaimsPrincipal principal,
            IEnumerable<int> upperUnitIds,
            CancellationToken cancellationToken = default);

        // Epic 5375 OQ-1: resolves the writable set once per request so a per-row move verdict is not
        // one permission check per Portfolio per row.
        Task<IReadOnlyList<int>> GetWritableUpperUnitIdsAsync(
            ClaimsPrincipal principal,
            IEnumerable<int> upperUnitIds,
            CancellationToken cancellationToken = default);


        Task<bool> CanReadTeamAsync(ClaimsPrincipal principal, int teamId, CancellationToken cancellationToken = default);

        Task<bool> CanWriteTeamAsync(ClaimsPrincipal principal, int teamId, CancellationToken cancellationToken = default);

        Task<bool> CanReadPortfolioAsync(ClaimsPrincipal principal, int portfolioId, CancellationToken cancellationToken = default);

        Task<bool> CanWritePortfolioAsync(ClaimsPrincipal principal, int portfolioId, CancellationToken cancellationToken = default);

        Task<bool> CanCreateTeamAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);

        Task<bool> CanCreatePortfolioAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);

        Task<bool> CanSatisfyRequirementAsync(
            ClaimsPrincipal principal,
            RbacGuardRequirement requirement,
            int? scopeId = null,
            CancellationToken cancellationToken = default);

        Task<UserAuthorizationSummary> GetAuthorizationSummaryAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> BootstrapCurrentUserAsSystemAdminAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> GrantSystemAdminAsync(int userProfileId, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> RevokeSystemAdminAsync(int userProfileId, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> DeleteUserAsync(int userProfileId, CancellationToken cancellationToken = default);

        Task<bool> CanManageRbacAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);

        Task<bool> IsRestrictedApiKeyAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);

        Task<bool> CanManageTeamMembershipAsync(ClaimsPrincipal principal, int teamId, CancellationToken cancellationToken = default);

        Task<bool> CanManagePortfolioMembershipAsync(ClaimsPrincipal principal, int portfolioId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RbacScopedMemberSummary>> GetTeamMembersAsync(int teamId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RbacScopedMemberSummary>> GetPortfolioMembersAsync(int portfolioId, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> SetTeamMemberRoleAsync(int userProfileId, int teamId, UserRole role, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> SetPortfolioMemberRoleAsync(int userProfileId, int portfolioId, UserRole role, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> RemoveTeamMemberAsync(int userProfileId, int teamId, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> RemovePortfolioMemberAsync(int userProfileId, int portfolioId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes every assignment on one Team or Portfolio: each user permission, group mapping and API-key row on it,
        /// and each API key left with no row, since a key with no row reads as its owner's full access. Clean-up after the
        /// unit is deleted, so it checks neither enforcement nor licence. The System scope is refused.
        /// </summary>
        Task<RbacOperationResult> RemoveUnitAssignmentsAsync(PermissionScopeType scopeType, int scopeId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RbacGroupMappingSummary>> GetGroupMappingsAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RbacGroupMappingSummary>> GetTeamGroupMappingsAsync(int teamId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RbacGroupMappingSummary>> GetPortfolioGroupMappingsAsync(int portfolioId, CancellationToken cancellationToken = default);

        Task<bool> TeamExistsAsync(int teamId, CancellationToken cancellationToken = default);

        Task<bool> PortfolioExistsAsync(int portfolioId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SystemWideRule>> GetTeamSystemWideRulesAsync(int teamId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SystemWideRule>> GetPortfolioSystemWideRulesAsync(int portfolioId, CancellationToken cancellationToken = default);

        Task<EveryoneSignedInSetting> GetEveryoneSignedInAsync(CancellationToken cancellationToken = default);

        Task<RbacOperationResult> SetEveryoneSignedInAsync(
            ClaimsPrincipal caller,
            bool everyoneCanView,
            Guid? concurrencyToken,
            CancellationToken cancellationToken = default);

        Task<RbacOperationResult> CreateGroupMappingAsync(
            string groupValue,
            UserRole role,
            PermissionScopeType scopeType,
            int? scopeId,
            CancellationToken cancellationToken = default);

        /// <summary>Adds a group rule on a scope; with a level, the number names the unit on that level.</summary>
        Task<RbacOperationResult> CreateGroupMappingAsync(
            string groupValue,
            UserRole role,
            PermissionScopeType scopeType,
            int? level,
            int? scopeId,
            CancellationToken cancellationToken = default);

        Task<RbacOperationResult> RemoveGroupMappingAsync(int mappingId, CancellationToken cancellationToken = default);

        Task<RbacOperationResult> UpdateGroupMappingRoleAsync(
            int mappingId,
            UserRole role,
            Guid? concurrencyToken,
            CancellationToken cancellationToken = default);

        Task<RbacOperationResult> GrantCreatorTeamAdminAsync(
            int userProfileId,
            int teamId,
            CancellationToken cancellationToken = default);

        Task<RbacOperationResult> GrantCreatorPortfolioAdminAsync(
            int userProfileId,
            int portfolioId,
            CancellationToken cancellationToken = default);

        Task EnsureCreatorTeamAdminAsync(
            ClaimsPrincipal principal,
            int teamId,
            CancellationToken cancellationToken = default);

        Task EnsureCreatorPortfolioAdminAsync(
            ClaimsPrincipal principal,
            int portfolioId,
            CancellationToken cancellationToken = default);
    }
}