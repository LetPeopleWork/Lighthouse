using Lighthouse.Backend.Models;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.Modules.Access.Contracts;

namespace Lighthouse.Backend.Modules.Access.Application
{
    public class RbacAdministrationService(
        LighthouseAppContext context,
        IOptions<AuthorizationConfiguration> configuration,
        ILicenseService licenseService,
        ICurrentUserProfileService currentUserProfileService,
        ILogger<RbacAdministrationService> logger,
        TimeProvider timeProvider) : IRbacAdministrationService
    {
        private const int AttemptsToRemoveUnitAssignments = 5;

        public async Task<RbacStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        {
            var hasSystemAdmin = await HasSystemAdminAsync(cancellationToken);
            var premiumGateSatisfied = licenseService.CanUsePremiumFeatures();
            var readyForEnablement = await IsEnforcementGateSatisfiedAsync(cancellationToken);
            var config = configuration.Value;
            var unassignedUserCount = await GetUnassignedUserCountAsync(cancellationToken);

            return new RbacStatus
            {
                Enabled = config.Enabled,
                PremiumGateSatisfied = premiumGateSatisfied,
                HasSystemAdmin = hasSystemAdmin,
                HasEmergencyAdminConfigured = config.HasEmergencyAdmins,
                ReadyForEnablement = readyForEnablement,
                UnassignedUserCount = unassignedUserCount,
                GroupClaimName = string.IsNullOrWhiteSpace(config.GroupClaimName) ? null : config.GroupClaimName,
            };
        }

        public Task<bool> IsRbacEnforcedAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(configuration.Value.Enabled);
        }

        public async Task<IReadOnlyList<RbacUserSummary>> GetUsersAsync(CancellationToken cancellationToken = default)
        {
            var systemAdminIds = await GetUserIdOfEachSystemAdminRowAsync(cancellationToken);

            var usersWithAnyAssignment = await context.UserPermissions
                .Select(p => p.UserProfileId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var systemAdminIdSet = systemAdminIds.ToHashSet();
            var assignedUserIdSet = usersWithAnyAssignment.ToHashSet();
            var emergencySubjects = configuration.Value.EmergencySystemAdminSubjects;

            var users = await context.UserProfiles
                .OrderBy(p => p.DisplayName)
                .ThenBy(p => p.Email)
                .Select(p => new RbacUserSummary
                {
                    Id = p.Id,
                    Subject = p.Subject,
                    DisplayName = p.DisplayName,
                    Email = p.Email,
                    IsSystemAdmin = systemAdminIdSet.Contains(p.Id),
                    IsUnassigned = !assignedUserIdSet.Contains(p.Id),
                })
                .ToListAsync(cancellationToken);

            return users
                .Select(u => u with
                {
                    IsEmergencyAdmin = emergencySubjects.Any(s => string.Equals(s, u.Subject, StringComparison.Ordinal)),
                })
                .ToList();
        }

        public async Task<IReadOnlyList<int>> GetReadableTeamIdsAsync(
            ClaimsPrincipal principal,
            IEnumerable<int> teamIds,
            CancellationToken cancellationToken = default)
        {
            var distinctTeamIds = teamIds.Distinct().ToArray();

            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return distinctTeamIds;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return [];
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return distinctTeamIds;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return [];
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);

            return distinctTeamIds
                .Where(teamId => effectiveAccess.CanRead(UnitId.ForTeam(teamId)))
                .ToList();
        }

        public async Task<IReadOnlyList<int>> GetReadableUpperUnitIdsAsync(
            ClaimsPrincipal principal,
            IEnumerable<int> upperUnitIds,
            CancellationToken cancellationToken = default)
        {
            var distinctUpperUnitIds = upperUnitIds.Distinct().ToArray();

            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return distinctUpperUnitIds;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return [];
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return distinctUpperUnitIds;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return [];
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);

            var upperUnits = await UpperUnitsNumberedAsync(distinctUpperUnitIds, cancellationToken);
            return distinctUpperUnitIds
                .Where(upperUnitId => effectiveAccess.CanRead(upperUnits[upperUnitId]))
                .ToList();
        }

        /// <summary>
        /// The write twin of <see cref="GetReadableUpperUnitIdsAsync"/>, kept branch-for-branch identical with the
        /// write check swapped in: any other difference between the two silently grants more than it should.
        /// </summary>
        public async Task<IReadOnlyList<int>> GetWritableUpperUnitIdsAsync(
            ClaimsPrincipal principal,
            IEnumerable<int> upperUnitIds,
            CancellationToken cancellationToken = default)
        {
            var distinctUpperUnitIds = upperUnitIds.Distinct().ToArray();

            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return distinctUpperUnitIds;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return [];
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return distinctUpperUnitIds;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return [];
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);

            var upperUnits = await UpperUnitsNumberedAsync(distinctUpperUnitIds, cancellationToken);
            return distinctUpperUnitIds
                .Where(upperUnitId => effectiveAccess.CanWrite(upperUnits[upperUnitId]))
                .ToList();
        }


        public async Task<bool> CanReadTeamAsync(ClaimsPrincipal principal, int teamId, CancellationToken cancellationToken = default)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return true;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return false;
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return true;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);
            return effectiveAccess.CanRead(UnitId.ForTeam(teamId));
        }

        public async Task<bool> CanWriteTeamAsync(ClaimsPrincipal principal, int teamId, CancellationToken cancellationToken = default)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return true;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return false;
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return true;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);
            return effectiveAccess.CanWrite(UnitId.ForTeam(teamId));
        }

        public async Task<bool> CanReadPortfolioAsync(ClaimsPrincipal principal, int portfolioId, CancellationToken cancellationToken = default)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return true;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return false;
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return true;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);
            return effectiveAccess.CanRead(await UpperUnitNumberedAsync(portfolioId, cancellationToken));
        }

        public async Task<bool> CanWritePortfolioAsync(ClaimsPrincipal principal, int portfolioId, CancellationToken cancellationToken = default)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return true;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return false;
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return true;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);
            return effectiveAccess.CanWrite(await UpperUnitNumberedAsync(portfolioId, cancellationToken));
        }

        public async Task<bool> CanCreateTeamAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return true;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return false;
            }

            return await CanManageRbacAsync(principal, cancellationToken);
        }

        public async Task<bool> CanCreatePortfolioAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return await HasAnyTeamAsync(cancellationToken);
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return false;
            }

            if (!await CanManageRbacAsync(principal, cancellationToken))
            {
                return false;
            }

            return await HasAnyTeamAsync(cancellationToken);
        }

        public async Task<bool> CanSatisfyRequirementAsync(
            ClaimsPrincipal principal,
            RbacGuardRequirement requirement,
            int? scopeId = null,
            CancellationToken cancellationToken = default)
        {
            return requirement switch
            {
                RbacGuardRequirement.SystemAdmin => !await IsRbacEnforcedAsync(cancellationToken)
                    || await CanManageRbacAsync(principal, cancellationToken),
                RbacGuardRequirement.TeamRead => scopeId.HasValue
                    && await CanReadTeamAsync(principal, scopeId.Value, cancellationToken),
                RbacGuardRequirement.TeamWrite => scopeId.HasValue
                    && await CanWriteTeamAsync(principal, scopeId.Value, cancellationToken),
                RbacGuardRequirement.PortfolioRead => scopeId.HasValue
                    && await CanReadPortfolioAsync(principal, scopeId.Value, cancellationToken),
                RbacGuardRequirement.PortfolioWrite => scopeId.HasValue
                    && await CanWritePortfolioAsync(principal, scopeId.Value, cancellationToken),
                RbacGuardRequirement.CanCreateTeam => await CanCreateTeamAsync(principal, cancellationToken),
                RbacGuardRequirement.CanCreatePortfolio => await CanCreatePortfolioAsync(principal, cancellationToken),
                RbacGuardRequirement.CanDeleteUnit => await CanDeleteUnitAsync(principal, cancellationToken),
                RbacGuardRequirement.SystemAdminOrBootstrap => !await IsRbacEnforcedAsync(cancellationToken)
                    || (await GetBootstrapPolicyAsync(cancellationToken)).IsOpen
                    || await CanManageRbacAsync(principal, cancellationToken),
                RbacGuardRequirement.AnyScopedAdmin => await CanSatisfyAnyScopedAdminAsync(principal, cancellationToken),
                RbacGuardRequirement.TeamContribute => scopeId.HasValue
                    && await CanReadTeamAsync(principal, scopeId.Value, cancellationToken),
                _ => false,
            };
        }

        // Deleting has its own rule so a change to who may create cannot quietly change who may delete.
        private async Task<bool> CanDeleteUnitAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return true;
            }

            return await IsEnforcementGateSatisfiedAsync(cancellationToken)
                && await CanManageRbacAsync(principal, cancellationToken);
        }

        private async Task<bool> CanSatisfyAnyScopedAdminAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return true;
            }

            if (!await IsEnforcementGateSatisfiedAsync(cancellationToken))
            {
                return false;
            }

            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return true;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);

            return effectiveAccess.AdministersAnyUnit;
        }

        public async Task<UserAuthorizationSummary> GetAuthorizationSummaryAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
        {
            var isRbacEnabled = await IsRbacEnforcedAsync(cancellationToken);

            if (!isRbacEnabled)
            {
                return new UserAuthorizationSummary
                {
                    IsRbacEnabled = false,
                    IsSystemAdmin = true,
                    CanCreateTeam = true,
                    CanCreatePortfolio = await HasAnyTeamAsync(cancellationToken),
                    SystemAdminDisplayNames = [],
                };
            }

            // While nobody can administer yet, every signed-in user may reach the Access page to make themselves
            // the first System Admin.
            if ((await GetBootstrapPolicyAsync(cancellationToken)).IsOpen)
            {
                return new UserAuthorizationSummary
                {
                    IsRbacEnabled = true,
                    IsSystemAdmin = true,
                    CanCreateTeam = true,
                    CanCreatePortfolio = await HasAnyTeamAsync(cancellationToken),
                    SystemAdminDisplayNames = [],
                };
            }

            var isSystemAdmin = await CanManageRbacAsync(principal, cancellationToken);
            var canCreateTeam = await CanCreateTeamAsync(principal, cancellationToken);
            var canCreatePortfolio = await CanCreatePortfolioAsync(principal, cancellationToken);
            var systemAdminDisplayNames = await GetSystemAdminDisplayNamesAsync(cancellationToken);

            IReadOnlyList<AdminUnit> adminUnits = [];

            if (!isSystemAdmin
                && await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken) is { } currentUser)
            {
                var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);
                var storedUnits = await context.Set<Unit>()
                    .OrderBy(unit => unit.LevelId).ThenBy(unit => unit.Id)
                    .Select(unit => new { unit.LevelId, unit.Id })
                    .ToListAsync(cancellationToken);
                adminUnits = [.. effectiveAccess.AdministeredUnits(storedUnits.Select(unit => new UnitId(LevelId.FromNumber(unit.LevelId), unit.Id))).Select(AdminUnit.From)];
            }

            return new UserAuthorizationSummary
            {
                IsRbacEnabled = true,
                IsSystemAdmin = isSystemAdmin,
                CanCreateTeam = canCreateTeam,
                CanCreatePortfolio = canCreatePortfolio,
                SystemAdminDisplayNames = systemAdminDisplayNames,
                AdminUnits = adminUnits,
            };
        }

        public async Task<RbacOperationResult> BootstrapCurrentUserAsSystemAdminAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
        {
            var claim = (await GetBootstrapPolicyAsync(cancellationToken)).Claim();
            if (!claim.Succeeded)
            {
                return claim;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                logger.LogWarning("RBAC bootstrap rejected due to missing stable subject claim");
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.MissingStableSubject,
                    "Current user does not contain a stable subject claim.");
            }

            var result = await GrantSystemAdminAsync(currentUser.Id, cancellationToken);
            return result;
        }

        public async Task<RbacOperationResult> GrantSystemAdminAsync(int userProfileId, CancellationToken cancellationToken = default)
        {
            if (!await IsKnownAsync(userProfileId, cancellationToken))
            {
                return UserNotFound();
            }

            var user = await GetUserWithPermissionsAsync(userProfileId, cancellationToken);
            return await StoreAsync(user.GiveSystemAdmin(timeProvider.GetUtcNow().UtcDateTime), cancellationToken);
        }

        public async Task<RbacOperationResult> RevokeSystemAdminAsync(int userProfileId, CancellationToken cancellationToken = default)
        {
            var removing = await AskLastSystemAdminPolicyToRemoveAsync(userProfileId, cancellationToken);
            if (!removing.Succeeded)
            {
                return removing;
            }

            var user = await GetUserWithPermissionsAsync(userProfileId, cancellationToken);
            return await StoreAsync(user.TakeSystemAdmin(), cancellationToken);
        }

        public async Task<RbacOperationResult> DeleteUserAsync(int userProfileId, CancellationToken cancellationToken = default)
        {
            var userProfile = await context.UserProfiles
                .SingleOrDefaultAsync(p => p.Id == userProfileId, cancellationToken);

            if (userProfile is null)
            {
                return UserNotFound();
            }

            var removing = await AskLastSystemAdminPolicyToRemoveAsync(userProfileId, cancellationToken);
            if (!removing.Succeeded)
            {
                return removing;
            }

            var permissions = await context.UserPermissions
                .Where(p => p.UserProfileId == userProfileId)
                .ToListAsync(cancellationToken);

            context.UserPermissions.RemoveRange(permissions);
            context.UserProfiles.Remove(userProfile);
            await context.SaveChangesAsync(cancellationToken);

            return RbacOperationResult.Success();
        }

        public async Task<bool> CanManageRbacAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
        {
            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var emergencySubjects = configuration.Value.EmergencySystemAdminSubjects;
            var isEmergencySystemAdmin = emergencySubjects
                .Any(subject => string.Equals(subject, currentUser.Subject, StringComparison.Ordinal));
            if (isEmergencySystemAdmin)
            {
                return true;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);

            return effectiveAccess.IsSystemAdmin;
        }

        public async Task<bool> IsRestrictedApiKeyAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
        {
            if (!TryGetApiKeyId(principal, out var apiKeyId))
            {
                return false;
            }

            return (await GetApiKeyWithPermissionsAsync(apiKeyId, cancellationToken)).IsLimited;
        }

        public async Task<bool> CanManageTeamMembershipAsync(ClaimsPrincipal principal, int teamId, CancellationToken cancellationToken = default)
        {
            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return true;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);

            return effectiveAccess.CanWrite(UnitId.ForTeam(teamId));
        }

        public async Task<bool> CanManagePortfolioMembershipAsync(ClaimsPrincipal principal, int portfolioId, CancellationToken cancellationToken = default)
        {
            if (await CanManageRbacAsync(principal, cancellationToken))
            {
                return true;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return false;
            }

            var effectiveAccess = await GetEffectiveAccessAsync(principal, currentUser, cancellationToken);

            return effectiveAccess.CanWrite(await UpperUnitNumberedAsync(portfolioId, cancellationToken));
        }

        public Task<IReadOnlyList<RbacScopedMemberSummary>> GetTeamMembersAsync(int teamId, CancellationToken cancellationToken = default)
        {
            return GetMembersAsync(UnitId.ForTeam(teamId), cancellationToken);
        }

        public async Task<IReadOnlyList<RbacScopedMemberSummary>> GetPortfolioMembersAsync(int portfolioId, CancellationToken cancellationToken = default)
        {
            return await GetMembersAsync(await UpperUnitNumberedAsync(portfolioId, cancellationToken), cancellationToken);
        }

        // On every level a member is Admin or Viewer of the unit, whichever kind of admin role an earlier release stored.
        private async Task<IReadOnlyList<RbacScopedMemberSummary>> GetMembersAsync(UnitId unit, CancellationToken cancellationToken)
        {
            var onTheUnit = PermissionScope.On(unit);
            var rowsOnTheUnit = await RowsOn(context.UserPermissions, unit).ToListAsync(cancellationToken);
            var roleByUser = rowsOnTheUnit
                .Select(row => (row.UserProfileId, Rule: row.ReadRule()))
                .Where(row => row.Rule.Scope == onTheUnit && RoleInScope.TryForMember(unit, row.Rule.Role, out _))
                .GroupBy(row => row.UserProfileId)
                .ToDictionary(
                    rows => rows.Key,
                    rows => rows.Any(row => row.Rule.Role == UserRole.UnitAdmin) ? UserRole.UnitAdmin : UserRole.Viewer);

            return await context.UserProfiles
                .OrderBy(x => x.DisplayName)
                .ThenBy(x => x.Email)
                .Select(x => new RbacScopedMemberSummary
                {
                    UserProfileId = x.Id,
                    Subject = x.Subject,
                    DisplayName = x.DisplayName,
                    Email = x.Email,
                    Role = roleByUser.ContainsKey(x.Id) ? roleByUser[x.Id] : null,
                })
                .ToListAsync(cancellationToken);
        }

        public Task<RbacOperationResult> SetTeamMemberRoleAsync(int userProfileId, int teamId, UserRole role, CancellationToken cancellationToken = default)
        {
            return SetMemberRoleAsync(userProfileId, UnitId.ForTeam(teamId), role, "Role is invalid for team scope.", cancellationToken);
        }

        public async Task<RbacOperationResult> SetPortfolioMemberRoleAsync(int userProfileId, int portfolioId, UserRole role, CancellationToken cancellationToken = default)
        {
            return await SetMemberRoleAsync(userProfileId, await UpperUnitNumberedAsync(portfolioId, cancellationToken), role, "Role is invalid for portfolio scope.", cancellationToken);
        }

        public Task<RbacOperationResult> RemoveTeamMemberAsync(int userProfileId, int teamId, CancellationToken cancellationToken = default)
        {
            return RemoveMemberAsync(userProfileId, UnitId.ForTeam(teamId), cancellationToken);
        }

        public async Task<RbacOperationResult> RemovePortfolioMemberAsync(int userProfileId, int portfolioId, CancellationToken cancellationToken = default)
        {
            return await RemoveMemberAsync(userProfileId, await UpperUnitNumberedAsync(portfolioId, cancellationToken), cancellationToken);
        }

        public async Task<RbacOperationResult> RemoveUnitAssignmentsAsync(PermissionScopeType scopeType, int scopeId, CancellationToken cancellationToken = default)
        {
            if (RoleInScope.IsTheOrganisation(scopeType))
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.NotAUnitScope,
                    $"Nothing was removed for the System scope with id {scopeId}: it is not a Team or a Portfolio, and removing its assignments would take every System Admin away. " +
                    "Ask for the scope of the deleted unit instead, Team or Portfolio, with its id.");
            }

            // Postgres runs with a retrying execution strategy, which refuses a user-initiated transaction unless the whole
            // unit of work is handed to it. SQLite's default strategy just invokes it.
            var strategy = context.Database.CreateExecutionStrategy();

            for (var attempt = 1; attempt <= AttemptsToRemoveUnitAssignments; attempt++)
            {
                if (await strategy.ExecuteAsync(() => TryRemoveUnitAssignmentsAsync(scopeType, scopeId, cancellationToken)))
                {
                    return RbacOperationResult.Success();
                }
            }

            return RbacOperationResult.Failure(
                RbacOperationErrorCodes.UnitAssignmentsKeptChanging,
                $"Nothing was removed for {scopeType} {scopeId}: an API key holding a row on it was changed by another deletion in each of {AttemptsToRemoveUnitAssignments} attempts. " +
                "Every key kept every row, so none was widened. Delete the unit's assignments again once the other deletions have finished.");
        }

        // One attempt in one transaction. Each API key holding a row on the scope is claimed by compare-and-set on its
        // concurrency token, so two deletions that share a key cannot both see the other's row and both leave the key with
        // none: the second claim finds the token changed and the attempt starts again, reading what the first committed.
        // Only the claimed keys lose their rows; a key that got its row after the read keeps it, and stays limited to a
        // unit that no longer exists, which grants nothing because unit ids are never reused.
        private async Task<bool> TryRemoveUnitAssignmentsAsync(PermissionScopeType scopeType, int scopeId, CancellationToken cancellationToken)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            var keysOnTheScope = await context.ApiKeys
                .AsNoTracking()
                .Where(key => context.ApiKeyPermissions.Any(row => row.ApiKeyId == key.Id && row.ScopeType == scopeType && row.ScopeId == scopeId))
                .OrderBy(key => key.Id)
                .Select(key => new { key.Id, key.ConcurrencyToken })
                .ToListAsync(cancellationToken);

            foreach (var key in keysOnTheScope)
            {
                var claimToken = Guid.NewGuid();
                var claimed = await context.ApiKeys
                    .Where(stored => stored.Id == key.Id && stored.ConcurrencyToken == key.ConcurrencyToken)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(stored => stored.ConcurrencyToken, claimToken), cancellationToken);

                if (claimed == 0)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return false;
                }
            }

            var claimedKeyIds = keysOnTheScope.Select(key => key.Id).ToList();

            await context.UserPermissions
                .Where(row => row.ScopeType == scopeType && row.ScopeId == scopeId)
                .ExecuteDeleteAsync(cancellationToken);
            await context.RbacGroupMappings
                .Where(row => row.ScopeType == scopeType && row.ScopeId == scopeId)
                .ExecuteDeleteAsync(cancellationToken);
            await context.ApiKeyPermissions
                .Where(row => row.ScopeType == scopeType && row.ScopeId == scopeId && claimedKeyIds.Contains(row.ApiKeyId))
                .ExecuteDeleteAsync(cancellationToken);
            await context.ApiKeys
                .Where(key => claimedKeyIds.Contains(key.Id) && !context.ApiKeyPermissions.Any(row => row.ApiKeyId == key.Id))
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        public async Task<IReadOnlyList<RbacGroupMappingSummary>> GetGroupMappingsAsync(CancellationToken cancellationToken = default)
        {
            var storedRows = await context.RbacGroupMappings
                .OrderBy(x => x.GroupValue)
                .ThenBy(x => x.ScopeType)
                .ThenBy(x => x.LevelId)
                .ThenBy(x => x.ScopeId)
                .ThenBy(x => x.Role)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);

            return storedRows
                .Select(RbacGroupMappingSummary.Of)
                .DistinctBy(x => (x.GroupValue, x.Role, x.ScopeType, x.Level, x.ScopeId))
                .ToList();
        }

        public Task<IReadOnlyList<RbacGroupMappingSummary>> GetTeamGroupMappingsAsync(int teamId, CancellationToken cancellationToken = default)
        {
            return GetGroupMappingsOnAsync(UnitId.ForTeam(teamId), cancellationToken);
        }

        public async Task<IReadOnlyList<RbacGroupMappingSummary>> GetPortfolioGroupMappingsAsync(int portfolioId, CancellationToken cancellationToken = default)
        {
            return await GetGroupMappingsOnAsync(await UpperUnitNumberedAsync(portfolioId, cancellationToken), cancellationToken);
        }

        private async Task<IReadOnlyList<RbacGroupMappingSummary>> GetGroupMappingsOnAsync(UnitId unit, CancellationToken cancellationToken)
        {
            var rows = await RowsOn(context.RbacGroupMappings, unit)
                .OrderBy(x => x.GroupValue)
                .ThenBy(x => x.Role)
                .ToListAsync(cancellationToken);
            return [.. rows.Select(RbacGroupMappingSummary.Of)];
        }

        // The rows on one unit, found by the unit's own level and number.
        private static IQueryable<TRow> RowsOn<TRow>(IQueryable<TRow> rows, UnitId unit)
            where TRow : class, IScopedRow
        {
            var levelId = unit.Level.Id;
            return rows.Where(row => (row.ScopeType == PermissionScopeType.Team || row.ScopeType == PermissionScopeType.Portfolio)
                && row.LevelId == levelId
                && row.ScopeId == unit.Number);
        }

        /// <summary>
        /// The unit an upper unit's number names, on whichever level it sits; upper units of every level share one number
        /// counter. A number no upper unit has names a unit that holds no role.
        /// </summary>
        private async Task<UnitId> UpperUnitNumberedAsync(int number, CancellationToken cancellationToken)
        {
            return (await UpperUnitsNumberedAsync([number], cancellationToken))[number];
        }

        /// <summary>The upper units these numbers name, each on its own level. A number no upper unit has names a unit that holds no role.</summary>
        private async Task<IReadOnlyDictionary<int, UnitId>> UpperUnitsNumberedAsync(IReadOnlyCollection<int> numbers, CancellationToken cancellationToken)
        {
            var stored = await context.Portfolios
                .Where(unit => numbers.Contains(unit.Id))
                .Select(unit => new { unit.LevelId, unit.Id })
                .ToListAsync(cancellationToken);
            var found = stored.ToDictionary(unit => unit.Id, unit => new UnitId(LevelId.FromNumber(unit.LevelId), unit.Id));
            return numbers.Distinct().ToDictionary(number => number, number => found.TryGetValue(number, out var unit) ? unit : UnitId.ForPortfolio(number));
        }

        private Task<PermissionScope> ScopeAskedAsync(PermissionScopeType kind, int? level, int? number, CancellationToken cancellationToken)
        {
            return AskedScope.ReadAsync(kind, level, number, UpperUnitNumberedAsync, cancellationToken);
        }

        public Task<bool> TeamExistsAsync(int teamId, CancellationToken cancellationToken = default)
            => context.Teams.AnyAsync(team => team.Id == teamId, cancellationToken);

        public Task<bool> PortfolioExistsAsync(int portfolioId, CancellationToken cancellationToken = default)
            => context.Portfolios.AnyAsync(portfolio => portfolio.Id == portfolioId, cancellationToken);

        public async Task<IReadOnlyList<SystemWideRule>> GetTeamSystemWideRulesAsync(int teamId, CancellationToken cancellationToken = default)
        {
            return await ReadSystemWideRulesReaching(UnitId.ForTeam(teamId), cancellationToken);
        }

        public async Task<IReadOnlyList<SystemWideRule>> GetPortfolioSystemWideRulesAsync(int portfolioId, CancellationToken cancellationToken = default)
        {
            return await ReadSystemWideRulesReaching(UnitId.ForPortfolio(portfolioId), cancellationToken);
        }

        private async Task<IReadOnlyList<SystemWideRule>> ReadSystemWideRulesReaching(UnitId unit, CancellationToken cancellationToken)
        {
            var storedRows = await context.RbacGroupMappings
                .Where(x => x.ScopeType == PermissionScopeType.AllUnits && x.ScopeId == null)
                .OrderBy(x => x.GroupValue)
                .ThenBy(x => x.Role)
                .ToListAsync(cancellationToken);

            SystemWideRule[] everyoneSignedIn = await TheSwitch.AnyAsync(setting => setting.EveryoneCanView, cancellationToken)
                ? [SystemWideRule.EveryoneSignedIn]
                : [];

            return everyoneSignedIn
                .Concat(storedRows
                    .Select(row => SystemWideRule.TryReading(row, unit, out var rule) ? rule : null)
                    .OfType<SystemWideRule>())
                .Distinct()
                .ToList();
        }

        public async Task<EveryoneSignedInSetting> GetEveryoneSignedInAsync(CancellationToken cancellationToken = default)
        {
            return await TheSwitch.FirstOrDefaultAsync(cancellationToken) ?? EveryoneSignedInSetting.Off();
        }

        public async Task<RbacOperationResult> SetEveryoneSignedInAsync(
            ClaimsPrincipal caller,
            bool everyoneCanView,
            Guid? concurrencyToken,
            CancellationToken cancellationToken = default)
        {
            if (!await CanSatisfyRequirementAsync(caller, RbacGuardRequirement.SystemAdmin, cancellationToken: cancellationToken))
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.NotSystemAdmin,
                    "Only a System Admin changes whether everyone signed in can view all Teams and Portfolios.");
            }

            if (concurrencyToken is not { } readToken)
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.MissingConcurrencyToken,
                    "The setting was sent without the token it was read with. Reload the page and try again.");
            }

            var stored = await TheSwitchToChange.FirstOrDefaultAsync(cancellationToken);

            if (stored is null)
            {
                context.EveryoneSignedInSettings.Add(EveryoneSignedInSetting.StoredAs(everyoneCanView));
            }
            else
            {
                stored.ChangeTo(everyoneCanView);
                context.ApplyConcurrencyTokenForEdit(stored, readToken);
            }

            await context.SaveChangesAsync(cancellationToken);

            return RbacOperationResult.Success();
        }

        // The instance keeps one switch; should a second row ever appear, the oldest is the one read and saved.
        private IQueryable<EveryoneSignedInSetting> TheSwitchToChange => context.EveryoneSignedInSettings
            .OrderBy(setting => setting.Id)
            .Take(1);

        private IQueryable<EveryoneSignedInSetting> TheSwitch => TheSwitchToChange.AsNoTracking();

        // Read synchronously because the unit roles that need it are worked out lazily, on the first unit question.
        private bool EveryoneSignedInCanView()
        {
            return TheSwitch.Any(setting => setting.EveryoneCanView);
        }

        public async Task<RbacOperationResult> CreateGroupMappingAsync(
            string groupValue,
            UserRole role,
            PermissionScopeType scopeType,
            int? scopeId,
            CancellationToken cancellationToken = default)
        {
            return await CreateGroupMappingAsync(groupValue, role, scopeType, level: null, scopeId, cancellationToken);
        }

        public async Task<RbacOperationResult> CreateGroupMappingAsync(
            string groupValue,
            UserRole role,
            PermissionScopeType scopeType,
            int? level,
            int? scopeId,
            CancellationToken cancellationToken = default)
        {
            var normalizedGroupValue = groupValue.Trim();
            if (string.IsNullOrWhiteSpace(normalizedGroupValue))
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.InvalidScopeForRole,
                    "Group value is required.");
            }

            var scope = await ScopeAskedAsync(scopeType, level, scopeId, cancellationToken);
            var rule = new PermissionRule(scope, StoredRole.Read(role, scope));
            if (!RoleInScope.TryForGroupRule(rule, out _))
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.InvalidScopeForRole,
                    "Role is invalid for the provided scope.");
            }

            var adding = (await GetGroupRuleUniquenessPolicyAsync(normalizedGroupValue, cancellationToken)).Adding(rule);
            if (!adding.Succeeded)
            {
                return adding;
            }

            var mapping = new RbacGroupMapping
            {
                GroupValue = normalizedGroupValue,
                Role = StoredRole.Write(rule.Role, scope),
            };
            mapping.PlaceOn(scope);
            context.RbacGroupMappings.Add(mapping);

            await context.SaveChangesAsync(cancellationToken);

            return RbacOperationResult.Success();
        }

        public async Task<RbacOperationResult> RemoveGroupMappingAsync(int mappingId, CancellationToken cancellationToken = default)
        {
            var mapping = await context.RbacGroupMappings
                .SingleOrDefaultAsync(x => x.Id == mappingId, cancellationToken);

            if (mapping is null)
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.GroupMappingNotFound,
                    "Group mapping was not found.");
            }

            // Two equal rows can be stored by two System Admins adding the same rule at once, because a unique index
            // treats a missing unit as distinct. A twin left behind would keep granting the role, so all go together.
            var equalRows = await context.RbacGroupMappings
                .Where(x => x.GroupValue == mapping.GroupValue
                    && x.Role == mapping.Role
                    && x.ScopeType == mapping.ScopeType
                    && x.LevelId == mapping.LevelId
                    && x.ScopeId == mapping.ScopeId)
                .ToListAsync(cancellationToken);

            context.RbacGroupMappings.RemoveRange(equalRows);
            await context.SaveChangesAsync(cancellationToken);

            return RbacOperationResult.Success();
        }

        public async Task<RbacOperationResult> UpdateGroupMappingRoleAsync(
            int mappingId,
            UserRole role,
            Guid? concurrencyToken,
            CancellationToken cancellationToken = default)
        {
            var mapping = await context.RbacGroupMappings
                .SingleOrDefaultAsync(x => x.Id == mappingId, cancellationToken);

            if (mapping is null)
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.GroupMappingNotFound,
                    "Group mapping was not found.");
            }

            var storedRule = mapping.ReadRule();
            var newRole = StoredRole.Read(role, storedRule.Scope);
            if (!RoleInScope.TryForGroupRule(storedRule with { Role = newRole }, out _))
            {
                return RbacOperationResult.Failure(
                    RbacOperationErrorCodes.InvalidScopeForRole,
                    "Role is invalid for the provided scope.");
            }

            var changing = (await GetGroupRuleUniquenessPolicyAsync(mapping.GroupValue, cancellationToken)).Changing(storedRule, newRole);
            if (!changing.Succeeded)
            {
                return changing;
            }

            mapping.Role = StoredRole.Write(newRole, storedRule.Scope);

            if (concurrencyToken.HasValue)
            {
                context.ApplyConcurrencyTokenForEdit(mapping, concurrencyToken.Value);
            }

            await context.SaveChangesAsync(cancellationToken);

            return RbacOperationResult.Success();
        }

        /// <summary>
        /// Computes the effective access of the current principal. When an
        /// <c>api_key_id</c> claim is present (request authenticated via API key), the
        /// owner's access is limited to the per-key <see cref="ApiKeyPermission"/> rows the
        /// owner covers: a row counts only when the owner's role on that unit gives at least the
        /// row's role there (SystemAdmin reaches every scope; TeamAdmin on a Team and PortfolioAdmin
        /// on a Portfolio cover their unit; Viewer covers only Viewer; a role that does not belong to
        /// that kind of unit covers nothing).
        /// </summary>
        private async Task<EffectiveAccess> GetEffectiveAccessAsync(
            ClaimsPrincipal principal,
            UserProfile currentUser,
            CancellationToken cancellationToken)
        {
            var ownerAccess = await GetOwnerEffectiveAccessAsync(principal, currentUser, cancellationToken);

            if (!TryGetApiKeyId(principal, out var apiKeyId))
            {
                return ownerAccess;
            }

            var apiKey = await GetApiKeyWithPermissionsAsync(apiKeyId, cancellationToken);
            return apiKey.AccessOutOf(ownerAccess);
        }

        private async Task<EffectiveAccess> GetOwnerEffectiveAccessAsync(
            ClaimsPrincipal principal,
            UserProfile currentUser,
            CancellationToken cancellationToken)
        {
            var explicitPermissions = (await context.UserPermissions
                .AsNoTracking()
                .Where(permission => permission.UserProfileId == currentUser.Id)
                .ToListAsync(cancellationToken))
                .Select(permission => permission.ReadRule())
                .ToList();

            var groupRows = (await GetVirtualPermissionsAsync(principal, cancellationToken))
                .ToLookup(row => AppliesTo.TryFrom(row, out _));

            return EffectiveAccess.Resolve(
                ExplicitReplacesGroup([.. groupRows[false]], explicitPermissions),
                groupRows[true],
                EveryoneSignedInCanView);
        }

        // A role granted to the person directly replaces whatever their groups give on the same scope,
        // even a higher one. The direct rows take the place of the first group row they replace, so
        // the order in which units are listed stays the order of the group rows.
        private static IEnumerable<PermissionRule> ExplicitReplacesGroup(
            IReadOnlyList<PermissionRule> groupPermissions,
            IReadOnlyList<PermissionRule> explicitPermissions)
        {
            return groupPermissions
                .SelectMany(groupPermission => ExplicitOrGroupOnSameScope(groupPermission, explicitPermissions))
                .Concat(explicitPermissions);
        }

        private static List<PermissionRule> ExplicitOrGroupOnSameScope(
            PermissionRule groupPermission,
            IReadOnlyList<PermissionRule> explicitPermissions)
        {
            var explicitOnSameScope = explicitPermissions.Where(groupPermission.HasSameScopeAs).ToList();
            return explicitOnSameScope.Count > 0 ? explicitOnSameScope : [groupPermission];
        }

        private static bool TryGetApiKeyId(ClaimsPrincipal principal, out int apiKeyId)
        {
            apiKeyId = 0;
            var claimValue = principal.FindFirst("api_key_id")?.Value;
            if (string.IsNullOrWhiteSpace(claimValue))
            {
                return false;
            }

            return int.TryParse(claimValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out apiKeyId);
        }

        // Principals rebuilt from a stored credential or subject carry no live group
        // claims, so the stored snapshot is their only route to an RbacGroupMapping. An ordinary OIDC
        // cookie principal has no auth_method claim and never reaches the fallback.
        private static bool CannotCarryLiveGroupClaims(ClaimsPrincipal principal)
        {
            var authMethod = principal.FindFirst(ApiKeyPrincipalFactory.AuthMethodClaimType)?.Value;
            return authMethod is ApiKeyPrincipalFactory.AuthMethodValue or ApiKeyPrincipalFactory.AuthMethodEmbedValue;
        }

        private async Task<IReadOnlyList<PermissionRule>> GetVirtualPermissionsAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken)
        {
            var groupClaimName = configuration.Value.GroupClaimName;
            if (string.IsNullOrWhiteSpace(groupClaimName))
            {
                return [];
            }

            if (!GroupClaimParser.TryGetGroupValues(principal, groupClaimName, out var groupValues, out var hasUnsupportedFormat))
            {
                return [];
            }

            if (hasUnsupportedFormat)
            {
                logger.LogWarning(
                    "RBAC group claim payload for claim '{ClaimName}' used unsupported format. Falling back to explicit grants only.",
                    groupClaimName);
                return [];
            }

            if (groupValues.Count == 0 && CannotCarryLiveGroupClaims(principal))
            {
                groupValues = await LoadOwnerGroupSnapshotAsync(principal, cancellationToken);
            }

            if (groupValues.Count == 0)
            {
                return [];
            }

            return [.. (await context.RbacGroupMappings
                .AsNoTracking()
                .Where(mapping => groupValues.Contains(mapping.GroupValue))
                .ToListAsync(cancellationToken))
                .Select(mapping => mapping.ReadRule())];
        }

        private async Task<HashSet<string>> LoadOwnerGroupSnapshotAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken)
        {
            var ownerSubject = principal.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ownerSubject))
            {
                return [];
            }

            var snapshot = await context.UserProfiles
                .Where(p => p.Subject == ownerSubject)
                .Select(p => p.LastKnownGroupClaimValues)
                .SingleOrDefaultAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(snapshot))
            {
                return [];
            }

            try
            {
                var parsed = JsonSerializer.Deserialize<List<string>>(snapshot);
                if (parsed is null)
                {
                    return [];
                }

                return parsed
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .Select(v => v.Trim())
                    .ToHashSet(StringComparer.Ordinal);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to deserialise UserProfile.LastKnownGroupClaimValues snapshot for owner subject {Subject}. Falling back to empty.",
                    ownerSubject);
                return [];
            }
        }

        private async Task<GroupRuleUniquenessPolicy> GetGroupRuleUniquenessPolicyAsync(string groupValue, CancellationToken cancellationToken)
        {
            var rulesOfTheGroup = (await context.RbacGroupMappings
                .AsNoTracking()
                .Where(mapping => mapping.GroupValue == groupValue)
                .ToListAsync(cancellationToken))
                .Select(mapping => mapping.ReadRule());

            return new GroupRuleUniquenessPolicy(rulesOfTheGroup);
        }

        private Task<bool> IsKnownAsync(int userProfileId, CancellationToken cancellationToken)
        {
            return context.UserProfiles.AnyAsync(profile => profile.Id == userProfileId, cancellationToken);
        }

        private static RbacOperationResult UserNotFound()
        {
            return RbacOperationResult.Failure(
                RbacOperationErrorCodes.UserNotFound,
                "User profile was not found.");
        }

        private async Task<RbacOperationResult> SetMemberRoleAsync(
            int userProfileId,
            UnitId unit,
            UserRole role,
            string refusalOfTheRole,
            CancellationToken cancellationToken)
        {
            // An older client asks for the old admin role of the unit's kind, which is Admin of that unit.
            role = StoredRole.Read(role, PermissionScope.On(unit));
            if (!RoleInScope.TryForMember(unit, role, out _))
            {
                return RbacOperationResult.Failure(RbacOperationErrorCodes.InvalidRoleForScope, refusalOfTheRole);
            }

            if (!await IsKnownAsync(userProfileId, cancellationToken))
            {
                return UserNotFound();
            }

            var user = await GetUserWithPermissionsAsync(userProfileId, cancellationToken);
            return await StoreAsync(user.SetRoleOn(unit, role, timeProvider.GetUtcNow().UtcDateTime), cancellationToken);
        }

        private async Task<RbacOperationResult> RemoveMemberAsync(int userProfileId, UnitId unit, CancellationToken cancellationToken)
        {
            var user = await GetUserWithPermissionsAsync(userProfileId, cancellationToken);
            return await StoreAsync(user.Leave(unit), cancellationToken);
        }

        private async Task<UserWithPermissions> GetUserWithPermissionsAsync(int userProfileId, CancellationToken cancellationToken)
        {
            var rowsOfTheUser = await context.UserPermissions
                .Where(permission => permission.UserProfileId == userProfileId)
                .ToListAsync(cancellationToken);

            return new UserWithPermissions(userProfileId, rowsOfTheUser);
        }

        private async Task<RbacOperationResult> StoreAsync(PermissionRowChange change, CancellationToken cancellationToken)
        {
            context.UserPermissions.RemoveRange(change.RowsToRemove);
            context.UserPermissions.AddRange(change.RowsToAdd);
            await context.SaveChangesAsync(cancellationToken);
            return RbacOperationResult.Success();
        }

        private async Task<ApiKeyWithPermissions> GetApiKeyWithPermissionsAsync(int apiKeyId, CancellationToken cancellationToken)
        {
            var rowsOfTheKey = (await context.ApiKeyPermissions
                .AsNoTracking()
                .Where(permission => permission.ApiKeyId == apiKeyId)
                .ToListAsync(cancellationToken))
                .Select(permission => permission.ReadRule());

            return new ApiKeyWithPermissions(rowsOfTheKey);
        }

        private IQueryable<UserPermission> SystemAdminRows => context.UserPermissions
            .Where(permission => permission.ScopeType == PermissionScopeType.System && permission.Role == UserRole.SystemAdmin);

        private Task<bool> HasSystemAdminAsync(CancellationToken cancellationToken)
        {
            return SystemAdminRows.AnyAsync(cancellationToken);
        }

        private Task<List<int>> GetUserIdOfEachSystemAdminRowAsync(CancellationToken cancellationToken)
        {
            return SystemAdminRows
                .Select(permission => permission.UserProfileId)
                .ToListAsync(cancellationToken);
        }

        private async Task<RbacOperationResult> AskLastSystemAdminPolicyToRemoveAsync(int userProfileId, CancellationToken cancellationToken)
        {
            var userIdOfEachSystemAdminRow = await GetUserIdOfEachSystemAdminRowAsync(cancellationToken);
            return new LastSystemAdminPolicy(userIdOfEachSystemAdminRow).Removing(userProfileId);
        }

        private async Task<BootstrapPolicy> GetBootstrapPolicyAsync(CancellationToken cancellationToken)
        {
            // A configured emergency admin closes the claim either way, so the stored ones need no reading then.
            var emergencyAdminIsConfigured = configuration.Value.HasEmergencyAdmins;
            var systemAdminIsStored = !emergencyAdminIsConfigured && await HasSystemAdminAsync(cancellationToken);
            return new BootstrapPolicy(emergencyAdminIsConfigured, systemAdminIsStored);
        }

        private Task<bool> HasAnyTeamAsync(CancellationToken cancellationToken)
        {
            return context.Teams.AnyAsync(cancellationToken);
        }

        private Task<int> GetUnassignedUserCountAsync(CancellationToken cancellationToken)
        {
            return context.UserProfiles
                .CountAsync(
                    profile => !context.UserPermissions.Any(permission => permission.UserProfileId == profile.Id),
                    cancellationToken);
        }

        private async Task<IReadOnlyList<string>> GetSystemAdminDisplayNamesAsync(CancellationToken cancellationToken)
        {
            var identityRows = await SystemAdminRows
                .Join(
                    context.UserProfiles,
                    permission => permission.UserProfileId,
                    profile => profile.Id,
                    (_, profile) => new { profile.DisplayName })
                .ToListAsync(cancellationToken);

            return identityRows
                .Select(x => string.IsNullOrWhiteSpace(x.DisplayName) ? "System Admin" : x.DisplayName)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();
        }

        private async Task<bool> IsEnforcementGateSatisfiedAsync(CancellationToken cancellationToken)
        {
            if (!licenseService.CanUsePremiumFeatures())
            {
                return false;
            }

            return !(await GetBootstrapPolicyAsync(cancellationToken)).IsOpen;
        }

        public async Task<RbacOperationResult> GrantCreatorTeamAdminAsync(
            int userProfileId,
            int teamId,
            CancellationToken cancellationToken = default)
        {
            return await GrantScopedAdminAsync(userProfileId, UnitId.ForTeam(teamId), cancellationToken);
        }

        public async Task<RbacOperationResult> GrantCreatorPortfolioAdminAsync(
            int userProfileId,
            int portfolioId,
            CancellationToken cancellationToken = default)
        {
            return await GrantScopedAdminAsync(userProfileId, await UpperUnitNumberedAsync(portfolioId, cancellationToken), cancellationToken);
        }

        public Task EnsureCreatorTeamAdminAsync(
            ClaimsPrincipal principal,
            int teamId,
            CancellationToken cancellationToken = default)
        {
            return EnsureCreatorAdminAsync(
                principal,
                teamId,
                GrantCreatorTeamAdminAsync,
                cancellationToken);
        }

        public Task EnsureCreatorPortfolioAdminAsync(
            ClaimsPrincipal principal,
            int portfolioId,
            CancellationToken cancellationToken = default)
        {
            return EnsureCreatorAdminAsync(
                principal,
                portfolioId,
                GrantCreatorPortfolioAdminAsync,
                cancellationToken);
        }

        private async Task EnsureCreatorAdminAsync(
            ClaimsPrincipal principal,
            int scopeId,
            Func<int, int, CancellationToken, Task<RbacOperationResult>> grant,
            CancellationToken cancellationToken)
        {
            if (!await IsRbacEnforcedAsync(cancellationToken))
            {
                return;
            }

            var currentUser = await currentUserProfileService.GetOrCreateFromPrincipalAsync(principal, cancellationToken);
            if (currentUser is null)
            {
                return;
            }

            await grant(currentUser.Id, scopeId, cancellationToken);
        }

        private async Task<RbacOperationResult> GrantScopedAdminAsync(int userProfileId, UnitId unit, CancellationToken cancellationToken)
        {
            var user = await GetUserWithPermissionsAsync(userProfileId, cancellationToken);
            return await StoreAsync(user.SetRoleOn(unit, UserRole.UnitAdmin, timeProvider.GetUtcNow().UtcDateTime), cancellationToken);
        }
    }
}