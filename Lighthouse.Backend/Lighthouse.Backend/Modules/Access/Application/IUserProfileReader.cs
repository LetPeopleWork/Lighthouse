using Lighthouse.Backend.Models.Auth;

namespace Lighthouse.Backend.Modules.Access.Application
{
    /// <summary>Reads every stored user profile, tracked by the scoped context so a later save writes back what changed.</summary>
    public interface IUserProfileReader
    {
        IReadOnlyList<UserProfile> GetAll();
    }
}
