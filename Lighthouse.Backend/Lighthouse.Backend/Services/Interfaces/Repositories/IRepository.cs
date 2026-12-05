using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    internal interface IRepository<T> where T : class
    {
        void Add(T item);

        void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken);

        IEnumerable<T> GetAll();

        T? GetById(int id);

        void Remove(int id);

        void Remove(T? item);

        void Update(T item);

        Task Save();

        bool Exists(int id);
    }
}