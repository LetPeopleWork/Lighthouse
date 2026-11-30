using Lighthouse.Backend.Models.Authorization;

namespace Lighthouse.Backend.Modules.Access.Application
{
    /// <summary>Keeps the permission rows that restrict an API key to some units.</summary>
    public interface IApiKeyPermissionStore
    {
        IReadOnlyList<ApiKeyPermission> GetAll();

        void Add(ApiKeyPermission permission);

        /// <summary>Saves every pending change of the scoped context, so it joins the transaction the caller has open.</summary>
        Task Save();
    }
}
