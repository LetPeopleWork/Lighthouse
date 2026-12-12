using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public abstract class RepositoryBase<T> : IRepository<T> where T : class, IEntity
    {
        private readonly Func<LighthouseAppContext, DbSet<T>> dbSetGetter;
        private readonly ILogger<RepositoryBase<T>> logger;

        protected RepositoryBase(LighthouseAppContext context, Func<LighthouseAppContext, DbSet<T>> dbSetGetter, ILogger<RepositoryBase<T>> logger)
        {
            Context = context;
            this.dbSetGetter = dbSetGetter;
            this.logger = logger;
        }

        protected LighthouseAppContext Context { get; private set; }


        public virtual void Add(T item)
        {
            logger.LogDebug("Adding item {Item_Id}", item.Id);
            dbSetGetter(Context).Add(item);
        }

        public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken)
        {
            Context.ApplyConcurrencyTokenForEdit(entity, clientToken);
        }

        public virtual bool Exists(int id)
        {
            logger.LogDebug("Check if item exists with id {Id}", id);
            return FindByNumber(id) != null;
        }

        // A unit's key is its level and number, so it is looked up by number on its own set rather than by key; an entity
        // added in this scope and not saved yet is found too, as a lookup by key finds it.
        private T? FindByNumber(int id)
            => dbSetGetter(Context).Local.FirstOrDefault(item => item.Id == id) ?? dbSetGetter(Context).SingleOrDefault(item => item.Id == id);

        protected bool Exists(Expression<Func<T, bool>> predicate)
        {
            return GetByPredicate(predicate) != null;
        }

        public virtual IEnumerable<T> GetAll()
        {
            return dbSetGetter(Context).ToList();
        }

        public virtual T? GetById(int id)
        {
            return dbSetGetter(Context).SingleOrDefault(t => t.Id == id);
        }

        protected virtual T? GetByPredicate(Expression<Func<T, bool>> predicate)
        {
            return dbSetGetter(Context).SingleOrDefault(predicate);
        }

        protected virtual IQueryable<T> GetAllByPredicate(Expression<Func<T, bool>> predicate)
        {
            return dbSetGetter(Context).Where(predicate);
        }

        public virtual void Remove(int id)
        {
            // Debug rather than Information: a refresh that prunes a few hundred stale items would
            // otherwise write a few hundred lines for an operator to scroll past, and the count already
            // reaches the update summary. The individual ids matter only to somebody debugging the pruning.
            logger.LogDebug("Removing item with Id {Id}", id);
            var itemToRemove = FindByNumber(id);

            Remove(itemToRemove);
        }

        public void Remove(T? item)
        {
            if (item != null)
            {
                dbSetGetter(Context).Remove(item);
            }
        }

        public async Task Save()
        {
            logger.LogDebug("Saving");
            await Context.SaveChangesAsync();
        }

        public void SaveSync()
        {
            Context.SaveChanges();
        }

        public void Update(T item)
        {
            logger.LogDebug("Updating item {Item_Id}", item.Id);
            dbSetGetter(Context).Update(item);
        }
    }
}