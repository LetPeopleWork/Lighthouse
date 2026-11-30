using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;

namespace Lighthouse.Backend.Modules.Access.Adapters.Persistence
{
    public sealed class UserProfileReader(LighthouseAppContext context) : IUserProfileReader
    {
        public IReadOnlyList<UserProfile> GetAll() => [.. context.UserProfiles];
    }
}
