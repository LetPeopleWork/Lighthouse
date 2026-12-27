using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.Access.Application
{
    public class ApiKeyCheck(
        IApiKeyRepository repository,
        IUserProfileReader userProfileReader,
        ILogger<ApiKeyCheck> logger,
        TimeProvider timeProvider,
        SlowKeyCheckLimit slowKeyCheckLimit) : IApiKeyCheck
    {
        public async Task<ApiKeyValidationResult> ValidateApiKeyWithOwnerAsync(string plainTextKey)
        {
            var (key, wait) = await FindOpenedKeyAsync(ApiKeyText.Read(plainTextKey));
            if (key is null)
            {
                return wait is { } left
                    ? ApiKeyValidationResult.TooManyAttempts(left)
                    : new ApiKeyValidationResult { IsValid = false };
            }

            var profiles = userProfileReader.GetAll().ToList();
            var ownerProfile = ApiKeyOwner.TryResolveOwnerProfile(key, profiles);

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

        private async Task<(ApiKey? Opened, TimeSpan? Wait)> FindOpenedKeyAsync(ApiKeyText? sent)
        {
            return sent switch
            {
                ApiKeyText.WithId withId => (await FindByPublicIdAsync(withId), null),
                ApiKeyText.WithoutId withoutId => await FindWithoutPublicIdAsync(withoutId),
                _ => (null, null),
            };
        }

        // The fast hash was computed when the text was read, so an unknown ID costs the same hash as a wrong secret.
        private async Task<ApiKey?> FindByPublicIdAsync(ApiKeyText.WithId sent)
        {
            var named = await repository.FindByPublicIdAsync(sent.PublicId);
            return named?.IsOpenedByDigest(sent.Digest) == true ? named : null;
        }

        private async Task<(ApiKey? Opened, TimeSpan? Wait)> FindWithoutPublicIdAsync(ApiKeyText.WithoutId sent)
        {
            var candidates = await repository.FindByDigestOrWithoutOneAsync(sent.Digest);

            // All fast hashes first: the slow check of a key nobody uses must not run before the right key is found.
            var openedFast = candidates.FirstOrDefault(key => key.IsOpenedByDigest(sent.Digest));
            if (openedFast is not null)
            {
                return (openedFast, null);
            }

            // One take for the request, however many keys it is then tried against.
            var toCheckSlowly = candidates.Where(key => key.NeedsTheSlowCheck).ToList();
            if (toCheckSlowly.Count > 0 && !slowKeyCheckLimit.TryTake(out var wait))
            {
                return (null, wait);
            }

            return (toCheckSlowly.Find(key => key.TryOpenBySlowCheck(sent.Text, sent.Digest)), null);
        }
    }
}
