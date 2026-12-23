using Lighthouse.Backend.Models.Auth;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IApiKeyRepository
    {
        IEnumerable<ApiKey> GetAll();

        ApiKey? GetById(int id);

        Task<ApiKey?> FindByPublicIdAsync(string publicId);

        bool Exists(int id);

        void Add(ApiKey item);

        void Remove(int id);

        Task Save();
    }
}
