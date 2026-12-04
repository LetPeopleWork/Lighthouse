using System.Linq.Expressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A repository of the test's own whose only purpose is to reach what every repository inherits for reading by a
    /// condition, for the tests whose subject is that inherited behaviour itself rather than a read a repository names.
    /// </summary>
    public sealed class ConditionReadingRepository<T>(LighthouseAppContext context, Func<LighthouseAppContext, DbSet<T>> table)
        : RepositoryBase<T>(context, table, NullLogger<RepositoryBase<T>>.Instance) where T : class, IEntity
    {
        public T? OneMatching(Expression<Func<T, bool>> condition) => GetByPredicate(condition);

        public List<T> AllMatching(Expression<Func<T, bool>> condition) => [.. GetAllByPredicate(condition)];

        public bool AnyMatching(Expression<Func<T, bool>> condition) => Exists(condition);
    }
}
