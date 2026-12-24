using Lighthouse.Backend.Models.Auth;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IApiKeyRepository
    {
        IEnumerable<ApiKey> GetAll();

        ApiKey? GetById(int id);

        Task<ApiKey?> FindByPublicIdAsync(string publicId);

        /// <summary>
        /// Both in one read, because a key can be given its fast hash by another request at any moment: between two reads
        /// it would be in neither answer, and a valid key would be refused.
        /// </summary>
        Task<IReadOnlyList<ApiKey>> FindByDigestOrWithoutOneAsync(string digest);

        bool Exists(int id);

        void Add(ApiKey item);

        void Remove(int id);

        Task Save();
    }
}
