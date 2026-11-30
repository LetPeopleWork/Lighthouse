using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;

namespace Lighthouse.Backend.Modules.Access.Adapters.Persistence
{
    public sealed class ApiKeyPermissionStore(LighthouseAppContext context) : IApiKeyPermissionStore
    {
        public IReadOnlyList<ApiKeyPermission> GetAll() => [.. context.ApiKeyPermissions];

        public void Add(ApiKeyPermission permission) => context.ApiKeyPermissions.Add(permission);

        public async Task Save() => await context.SaveChangesAsync();
    }
}
