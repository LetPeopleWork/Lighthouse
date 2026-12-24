using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class ApiKeyRepository(LighthouseAppContext context, ILogger<ApiKeyRepository> logger)
        : RepositoryBase<ApiKey>(context, ctx => ctx.ApiKeys, logger), IApiKeyRepository
    {
        public Task<ApiKey?> FindByPublicIdAsync(string publicId)
        {
            return Context.ApiKeys.SingleOrDefaultAsync(key => key.PublicId == publicId);
        }

        public async Task<IReadOnlyList<ApiKey>> FindByDigestOrWithoutOneAsync(string digest)
        {
            return await Context.ApiKeys.Where(key => key.KeyDigest == digest || key.KeyDigest == null).ToListAsync();
        }
    }
}
