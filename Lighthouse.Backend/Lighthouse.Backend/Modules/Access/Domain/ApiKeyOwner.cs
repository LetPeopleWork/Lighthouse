using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Domain
{
    public static class ApiKeyOwner
    {
        public static string? TryResolveOwnerSubject(ApiKey apiKey, IReadOnlyList<UserProfile> profiles)
        {
            if (!string.IsNullOrWhiteSpace(apiKey.OwnerSubject))
            {
                return apiKey.OwnerSubject;
            }

            return TryResolveOwnerProfile(apiKey, profiles)?.Subject;
        }

        public static UserProfile? ResolveOwnerProfileBySubject(string ownerSubject, IReadOnlyList<UserProfile> profiles)
        {
            return profiles.SingleOrDefault(profile => string.Equals(profile.Subject, ownerSubject, StringComparison.Ordinal));
        }

        public static UserProfile? TryResolveOwnerProfile(ApiKey apiKey, IReadOnlyList<UserProfile> profiles)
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
    }
}
