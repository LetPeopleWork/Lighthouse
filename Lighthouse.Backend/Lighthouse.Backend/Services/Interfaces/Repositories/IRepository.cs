using System.Linq.Expressions;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IRepository<T> where T : class
    {
        void Add(T item);

        void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken);

        IEnumerable<T> GetAll();

        T? GetById(int id);

        T? GetByPredicate(Expression<Func<T, bool>> predicate);

        IQueryable<T> GetAllByPredicate(Expression<Func<T, bool>> predicate);

        void Remove(int id);

        void Remove(T? item);

        void Update(T item);

        Task Save();

        bool Exists(int id);

        bool Exists(Expression<Func<T, bool>> predicate);
    }
}