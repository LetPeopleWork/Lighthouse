using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using static Lighthouse.Backend.Tests.Architecture.RepositoryConditions.RepositoryConditionCallRule;

namespace Lighthouse.Backend.Tests.Architecture.RepositoryConditions.Controls
{
    /// <summary>
    /// A made-up repository shaped like the real one (a generic contract, a role port extending it, a generic
    /// base class and a repository deriving from it), and made-up callers that each ask it for a condition in
    /// one of the ways compiled code can. Bystanders ask for something else, ask a look-alike type, or are the
    /// repository itself. They prove the rule names every way of asking and leaves the rest alone, without any
    /// test code calling a real condition member.
    /// </summary>
    internal static class RepositoryConditionCallFixtures
    {
        public static string Namespace => typeof(RepositoryConditionCallFixtures).Namespace!;

        /// <summary>The real member names, declared on the made-up contract and base class.</summary>
        public static ConditionMembers Members { get; } = ConditionMembers.OfTheRepositories with
        {
            RepositoryContract = typeof(IMirrorRepository<>).FullName!,
            RepositoryBase = typeof(MirrorRepositoryBase<>).FullName!,
        };

        /// <summary>One caller per way of asking, with the member it asks.</summary>
        public static IReadOnlyList<ConditionCall> WaysOfAsking { get; } =
        [
            Asks<RolePortCaller>("GetAllByPredicate"),
            Asks<GenericContractCaller>("GetByPredicate"),
            Asks<LambdaCaller>("GetByPredicate"),
            Asks<AsyncCaller>("Exists"),
            Asks<ResolvedServiceCaller>("GetAllByPredicate"),
            Asks<ContractMethodGroupCaller>("GetByPredicate"),
            Asks<ConcreteMethodGroupCaller>("Exists"),
            Asks<ConcreteClassCaller>("GetAllByPredicate"),
        ];

        /// <summary>Types that must never be named: other members, a look-alike, and the repositories themselves.</summary>
        public static IReadOnlyList<string> Bystanders { get; } =
        [
            NameOf<OtherMembersCaller>(),
            NameOf<LookAlikeCaller>(),
            NameOf<MirrorRowRepository>(),
            typeof(MirrorRepositoryBase<>).FullName!,
        ];

        private static ConditionCall Asks<TCaller>(string memberName) => new(NameOf<TCaller>(), memberName);

        private static string NameOf<TType>() => typeof(TType).FullName!;

        internal sealed class MirrorRow
        {
            public int Id { get; init; }

            public string Name { get; init; } = string.Empty;
        }

        internal interface IMirrorRepository<T> where T : class
        {
            IEnumerable<T> GetAll();

            T? GetByPredicate(Expression<Func<T, bool>> predicate);

            IQueryable<T> GetAllByPredicate(Expression<Func<T, bool>> predicate);

            bool Exists(int id);

            bool Exists(Expression<Func<T, bool>> predicate);
        }

        internal interface IMirrorRowPort : IMirrorRepository<MirrorRow>
        {
            IReadOnlyList<MirrorRow> RowsNamed(string name);
        }

        internal abstract class MirrorRepositoryBase<T> : IMirrorRepository<T> where T : class
        {
            private readonly List<T> rows = [];

            public void Add(T row) => rows.Add(row);

            public IEnumerable<T> GetAll() => rows;

            public virtual T? GetByPredicate(Expression<Func<T, bool>> predicate) => rows.AsQueryable().SingleOrDefault(predicate);

            public virtual IQueryable<T> GetAllByPredicate(Expression<Func<T, bool>> predicate) => rows.AsQueryable().Where(predicate);

            public bool Exists(int id) => rows.Count > id;

            public bool Exists(Expression<Func<T, bool>> predicate) => GetByPredicate(predicate) is not null;
        }

        internal sealed class MirrorRowRepository : MirrorRepositoryBase<MirrorRow>, IMirrorRowPort
        {
            public IReadOnlyList<MirrorRow> RowsNamed(string name) => [.. GetAllByPredicate(row => row.Name == name)];

            public IReadOnlyList<MirrorRow?> RowsWithIds(IEnumerable<int> ids)
            {
                var repository = this;

                return [.. ids.Select(id => repository.GetByPredicate(row => row.Id == id))];
            }
        }

        internal sealed class LookAlikeFinder
        {
            public MirrorRow? GetByPredicate(Expression<Func<MirrorRow, bool>> predicate) => new[] { new MirrorRow() }.AsQueryable().SingleOrDefault(predicate);
        }

        internal sealed class RolePortCaller(IMirrorRowPort rows)
        {
            public int CountRowsWithAnId() => rows.GetAllByPredicate(row => row.Id > 0).Count();
        }

        internal sealed class GenericContractCaller(IMirrorRepository<MirrorRow> rows)
        {
            public MirrorRow? RowWithId(int id) => rows.GetByPredicate(row => row.Id == id);
        }

        internal sealed class LambdaCaller(IMirrorRepository<MirrorRow> rows)
        {
            public IReadOnlyList<MirrorRow?> RowsWithIds(IEnumerable<int> ids)
            {
                var source = rows;

                return [.. ids.Select(id => source.GetByPredicate(row => row.Id == id))];
            }
        }

        internal sealed class AsyncCaller(IMirrorRepository<MirrorRow> rows)
        {
            public async Task<bool> HasRowWithIdAsync(int id)
            {
                await Task.Yield();

                return rows.Exists(row => row.Id == id);
            }
        }

        internal sealed class ResolvedServiceCaller(IServiceProvider services)
        {
            public int CountRowsWithAnId() => services.GetRequiredService<IMirrorRepository<MirrorRow>>().GetAllByPredicate(row => row.Id > 0).Count();
        }

        internal sealed class ContractMethodGroupCaller(IMirrorRowPort rows)
        {
            public Func<Expression<Func<MirrorRow, bool>>, MirrorRow?> RowFinder() => rows.GetByPredicate;
        }

        internal sealed class ConcreteMethodGroupCaller(MirrorRowRepository rows)
        {
            public Func<Expression<Func<MirrorRow, bool>>, bool> ExistenceCheck() => rows.Exists;
        }

        internal sealed class ConcreteClassCaller(MirrorRowRepository rows)
        {
            public int CountRowsWithAnId() => rows.GetAllByPredicate(row => row.Id > 0).Count();
        }

        internal sealed class OtherMembersCaller(IMirrorRowPort rows)
        {
            public bool HasRowsNamedAda() => rows.GetAll().Any() && rows.Exists(1) && rows.RowsNamed("Ada").Count > 0;
        }

        internal sealed class LookAlikeCaller(LookAlikeFinder finder)
        {
            public MirrorRow? RowWithId(int id) => finder.GetByPredicate(row => row.Id == id);
        }
    }
}
