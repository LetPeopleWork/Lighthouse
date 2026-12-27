using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Access.Application
{
    public class ApiKeyManagement(
        IApiKeyRepository repository,
        IUserProfileReader userProfileReader,
        IApiKeyPermissionStore apiKeyPermissionStore,
        LighthouseAppContext context,
        IUnitReader units,
        ILogger<ApiKeyManagement> logger,
        TimeProvider timeProvider) : IApiKeyManagement
    {
        public async Task<PermissionRule> ReadAskedEntryAsync(ApiKeyScopeDto entry, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entry);
            var scope = await AskedScope.ReadAsync(entry.ScopeType, entry.Level, entry.ScopeId, UpperUnitNumbered, cancellationToken);
            return new PermissionRule(scope, StoredRole.Read(entry.Role, scope));
        }

        // Upper units of every level share one number counter, so a number names one upper unit; a number no upper unit
        // has names a unit that holds no role.
        private Task<UnitId> UpperUnitNumbered(int number, CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            return Task.FromResult(units.FindUpperUnit(number) is { } found ? UnitId.Of(found) : UnitId.ForPortfolio(number));
        }

        public Task<ApiKeyCreationResult> CreateApiKeyAsync(
            string name,
            string description,
            string createdByUser,
            string ownerSubject)
        {
            return CreateApiKeyAsync(name, description, createdByUser, ownerSubject, scope: null);
        }

        public async Task<ApiKeyCreationResult> CreateApiKeyAsync(
            string name,
            string description,
            string createdByUser,
            string ownerSubject,
            IReadOnlyList<ApiKeyScopeDto>? scope)
        {
            var newKey = ApiKeyText.Make();
            var ownerProfile = ApiKeyOwner.ResolveOwnerProfileBySubject(ownerSubject, userProfileReader.GetAll().ToList());
            var createdAt = timeProvider.GetUtcNow().UtcDateTime;

            var apiKey = new ApiKey
            {
                Name = name,
                Description = description,
                CreatedByUser = createdByUser,
                OwnerUserProfileId = ownerProfile?.Id,
                OwnerSubject = ownerSubject,
                CreatedAt = createdAt,
            };
            apiKey.ProtectWith(newKey.PublicId, newKey.Digest, newKey.Text);

            var limits = new List<PermissionRule>();
            foreach (var entry in scope ?? [])
            {
                limits.Add(await ReadAskedEntryAsync(entry));
            }

            var permissions = new ApiKeyWithPermissions(limits).RowsToStore(createdAt);

            // A limited key stored without its rows would be a full one. Postgres runs with a retrying execution strategy,
            // which refuses a user-initiated transaction unless the whole unit of work is handed to it. SQLite's default
            // strategy just invokes it.
            var strategy = context.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(() => StoreKeyWithItsPermissionsAsync(apiKey, permissions));

            return new ApiKeyCreationResult
            {
                Id = apiKey.Id,
                Name = apiKey.Name,
                Description = apiKey.Description,
                CreatedAt = apiKey.CreatedAt,
                PlainTextKey = newKey.Text,
            };
        }

        private async Task StoreKeyWithItsPermissionsAsync(ApiKey apiKey, IReadOnlyList<ApiKeyPermission> permissions)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                repository.Add(apiKey);
                await repository.Save();

                if (permissions.Count > 0)
                {
                    foreach (var permission in permissions)
                    {
                        permission.ApiKeyId = apiKey.Id;
                        apiKeyPermissionStore.Add(permission);
                    }

                    await apiKeyPermissionStore.Save();
                }

                await transaction.CommitAsync();
            }
            catch
            {
                // The rolled-back key and rows stay tracked otherwise, so a retry or the next save in this request
                // would write them again; their ids came from the rolled-back inserts, so a retry must get new ones.
                ForgetWhatTheFailedCreateAdded(apiKey, permissions);
                throw;
            }
        }

        private void ForgetWhatTheFailedCreateAdded(ApiKey apiKey, IReadOnlyList<ApiKeyPermission> permissions)
        {
            foreach (var permission in permissions)
            {
                context.Entry(permission).State = EntityState.Detached;
                permission.Id = 0;
            }

            context.Entry(apiKey).State = EntityState.Detached;
            apiKey.Id = 0;
        }

        public IEnumerable<ApiKeyInfo> GetApiKeysByOwnerSubject(string ownerSubject)
        {
            var profiles = userProfileReader.GetAll().ToList();
            var scopesByKeyId = BuildScopeIndex(apiKeyPermissionStore.GetAll().ToList());

            return repository.GetAll()
                .Where(k => string.Equals(ApiKeyOwner.TryResolveOwnerSubject(k, profiles), ownerSubject, StringComparison.Ordinal))
                .Select(k => new ApiKeyInfo
                {
                    Id = k.Id,
                    Name = k.Name,
                    Description = k.Description,
                    KeyStart = k.PublicId is null ? null : ApiKeyText.StartOf(k.PublicId),
                    CreatedAt = k.CreatedAt,
                    LastUsedAt = k.LastUsedAt,
                    Scopes = scopesByKeyId.TryGetValue(k.Id, out var scopes)
                        ? scopes
                        : Array.Empty<ApiKeyScopeInfo>(),
                });
        }

        private static Dictionary<int, IReadOnlyList<ApiKeyScopeInfo>> BuildScopeIndex(IReadOnlyList<ApiKeyPermission> permissions)
        {
            return permissions
                .GroupBy(permission => permission.ApiKeyId)
                .ToDictionary(
                    group => group.Key,
                    group => (IReadOnlyList<ApiKeyScopeInfo>)group
                        .Select(permission => new ApiKeyScopeInfo
                        {
                            Role = permission.ReadRule().Role,
                            ScopeType = permission.ScopeType,
                            Level = permission.LevelId,
                            ScopeId = permission.ScopeId,
                        })
                        .ToList());
        }

        public async Task<bool> DeleteApiKey(int id, string ownerSubject)
        {
            if (!repository.Exists(id))
            {
                return false;
            }

            var key = repository.GetById(id);
            if (key is null)
            {
                return false;
            }

            var profiles = userProfileReader.GetAll().ToList();
            var resolvedOwnerSubject = ApiKeyOwner.TryResolveOwnerSubject(key, profiles);

            if (!string.Equals(resolvedOwnerSubject, ownerSubject, StringComparison.Ordinal))
            {
                logger.LogWarning(
                    "API key {KeyId} deletion denied: requesting subject does not match the key owner",
                    id);
                return false;
            }

            repository.Remove(id);
            await repository.Save();
            return true;
        }
    }
}
