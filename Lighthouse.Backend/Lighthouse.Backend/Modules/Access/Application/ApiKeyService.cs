using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Modules.Access.Application
{
    public class ApiKeyService(
        IApiKeyRepository repository,
        IUserProfileReader userProfileReader,
        IApiKeyPermissionStore apiKeyPermissionStore,
        LighthouseAppContext context,
        IUnitReader units,
        ILogger<ApiKeyService> logger,
        TimeProvider timeProvider) : IApiKeyService
    {
        private const int KeyByteLength = 32;
        private const int SaltByteLength = 16;
        private const int Pbkdf2Iterations = 100_000;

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
            var plainTextKey = GenerateSecureKey();
            var salt = GenerateSalt();
            var hash = HashKey(plainTextKey, salt);
            var ownerProfile = ResolveOwnerProfileBySubject(ownerSubject, userProfileReader.GetAll().ToList());
            var createdAt = timeProvider.GetUtcNow().UtcDateTime;

            var apiKey = new ApiKey
            {
                Name = name,
                Description = description,
                CreatedByUser = createdByUser,
                OwnerUserProfileId = ownerProfile?.Id,
                OwnerSubject = ownerSubject,
                CreatedAt = createdAt,
                KeyHash = hash,
                Salt = salt,
            };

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
                PlainTextKey = plainTextKey,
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
                .Where(k => string.Equals(TryResolveOwnerSubject(k, profiles), ownerSubject, StringComparison.Ordinal))
                .Select(k => new ApiKeyInfo
                {
                    Id = k.Id,
                    Name = k.Name,
                    Description = k.Description,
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
            var resolvedOwnerSubject = TryResolveOwnerSubject(key, profiles);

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

        public async Task<ApiKeyValidationResult> ValidateApiKeyWithOwnerAsync(string plainTextKey)
        {
            if (string.IsNullOrEmpty(plainTextKey))
            {
                return new ApiKeyValidationResult { IsValid = false };
            }

            var key = FindMatchingKey(plainTextKey);
            if (key is null)
            {
                return new ApiKeyValidationResult { IsValid = false };
            }

            var profiles = userProfileReader.GetAll().ToList();
            var ownerProfile = TryResolveOwnerProfile(key, profiles);

            key.LastUsedAt = timeProvider.GetUtcNow().UtcDateTime;
            if (ownerProfile is not null)
            {
                key.OwnerUserProfileId = ownerProfile.Id;
                key.OwnerSubject = ownerProfile.Subject;
            }

            await repository.Save();

            if (ownerProfile is null)
            {
                logger.LogWarning(
                    "API key {KeyId} authenticated but owner is unlinked. Requests will use authenticated-read-only baseline until the key is reassigned or revoked",
                    key.Id);

                return new ApiKeyValidationResult
                {
                    IsValid = true,
                    ApiKeyId = key.Id,
                    OwnerResolutionState = ApiKeyOwnerResolutionState.Unlinked,
                };
            }

            logger.LogDebug(
                "API key {KeyId} authenticated with resolved owner subject {OwnerSubject}",
                key.Id,
                ownerProfile.Subject);

            return new ApiKeyValidationResult
            {
                IsValid = true,
                ApiKeyId = key.Id,
                OwnerResolutionState = ApiKeyOwnerResolutionState.Resolved,
                OwnerSubject = ownerProfile.Subject,
                OwnerDisplayName = ownerProfile.DisplayName,
                OwnerEmail = ownerProfile.Email,
            };
        }

        public async Task<bool> ValidateApiKeyAsync(string plainTextKey)
        {
            var result = await ValidateApiKeyWithOwnerAsync(plainTextKey);
            return result.IsValid;
        }

        private ApiKey? FindMatchingKey(string plainTextKey)
        {
            foreach (var key in repository.GetAll())
            {
                var expectedHash = HashKey(plainTextKey, key.Salt);
                if (CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(expectedHash),
                    Encoding.UTF8.GetBytes(key.KeyHash)))
                {
                    return key;
                }
            }

            return null;
        }

        private static string? TryResolveOwnerSubject(ApiKey apiKey, IReadOnlyList<UserProfile> profiles)
        {
            if (!string.IsNullOrWhiteSpace(apiKey.OwnerSubject))
            {
                return apiKey.OwnerSubject;
            }

            return TryResolveOwnerProfile(apiKey, profiles)?.Subject;
        }

        private static UserProfile? ResolveOwnerProfileBySubject(string ownerSubject, IReadOnlyList<UserProfile> profiles)
        {
            return profiles.SingleOrDefault(profile => string.Equals(profile.Subject, ownerSubject, StringComparison.Ordinal));
        }

        private static UserProfile? TryResolveOwnerProfile(ApiKey apiKey, IReadOnlyList<UserProfile> profiles)
        {
            if (apiKey.OwnerUserProfileId.HasValue)
            {
                var byId = profiles.SingleOrDefault(profile => profile.Id == apiKey.OwnerUserProfileId.Value);
                if (byId is not null)
                {
                    return byId;
                }
            }

            if (!string.IsNullOrWhiteSpace(apiKey.OwnerSubject))
            {
                var bySubject = profiles.SingleOrDefault(profile => string.Equals(profile.Subject, apiKey.OwnerSubject, StringComparison.Ordinal));
                if (bySubject is not null)
                {
                    return bySubject;
                }
            }

            if (string.IsNullOrWhiteSpace(apiKey.CreatedByUser))
            {
                return null;
            }

            var candidates = profiles
                .Where(profile =>
                    string.Equals(profile.DisplayName, apiKey.CreatedByUser, StringComparison.Ordinal)
                    || string.Equals(profile.Email, apiKey.CreatedByUser, StringComparison.OrdinalIgnoreCase))
                .DistinctBy(profile => profile.Id)
                .ToList();

            return candidates.Count == 1 ? candidates[0] : null;
        }

        private static string GenerateSecureKey()
        {
            var bytes = RandomNumberGenerator.GetBytes(KeyByteLength);
            return Convert.ToBase64String(bytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        private static string GenerateSalt()
        {
            var saltBytes = RandomNumberGenerator.GetBytes(SaltByteLength);
            return Convert.ToBase64String(saltBytes);
        }

        private static string HashKey(string plainTextKey, string salt)
        {
            var saltBytes = Convert.FromBase64String(salt);
            var keyBytes = Encoding.UTF8.GetBytes(plainTextKey);
            var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
                keyBytes,
                saltBytes,
                Pbkdf2Iterations,
                HashAlgorithmName.SHA256,
                32);
            return Convert.ToBase64String(hashBytes);
        }
    }
}
