using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IApiKeyRepository
    {
        IEnumerable<ApiKey> GetAll();

        ApiKey? GetById(int id);

        bool Exists(int id);

        void Add(ApiKey item);

        void Remove(int id);

        Task Save();
    }
}
