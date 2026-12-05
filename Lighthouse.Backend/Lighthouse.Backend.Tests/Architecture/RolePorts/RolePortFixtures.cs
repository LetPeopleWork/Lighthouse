using System.Linq.Expressions;
using Lighthouse.Backend.Tests.Architecture.RolePorts.HolderFixtures;
using Lighthouse.Backend.Tests.Architecture.RolePorts.HolderFixtures.Modules.Mirror;
using Lighthouse.Backend.Tests.Architecture.RolePorts.HolderFixtures.Modules.Mirror.Adapters.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Architecture.RolePorts
{
    /// <summary>
    /// A made-up generic repository contract and made-up ports, one per way a port can inherit it: a direct base,
    /// a base reached through another interface, two bases, and a generic constraint, plus a clean port that
    /// declares its own members and inherits nothing. They prove the rule names every way of inheriting and
    /// leaves a clean port alone, without a test depending on a real repository contract.
    /// </summary>
    internal static class RolePortFixtures
    {
        public static string MirrorContract { get; } = typeof(IMirrorRepository<>).FullName!;

        /// <summary>One port per way of inheriting the contract.</summary>
        public static IReadOnlyList<Type> WaysOfInheriting { get; } =
        [
            typeof(IDirectBasePort),
            typeof(IBaseThroughAnotherInterfacePort),
            typeof(ITwoBasesPort),
            typeof(IGenericConstraintPort<>),
        ];

        public static Type CleanPort { get; } = typeof(ICleanPort);

        /// <summary>The namespaces of the made-up holders of the contract, one per way a type can hold it and one per home.</summary>
        public const string HolderFixturesNamespacePattern = @"^Lighthouse\.Backend\.Tests\.Architecture\.RolePorts\.HolderFixtures(\.|$)";

        public static string MirrorRepositoryBase { get; } = typeof(MirrorRepositoryBase<>).FullName!;

        /// <summary>The holders outside the homes, one per way of holding the contract.</summary>
        public static IReadOnlyList<Type> HoldersOutsideTheHomes { get; } =
        [
            typeof(AFieldHolder),
            typeof(AConstructorParameterHolder),
            typeof(AGenericClassResolvingTheRepository<>),
            typeof(AGenericHelper),
            typeof(ATypeBesideTheModuleRegistration),
        ];

        /// <summary>One member the scan must name for each holder outside the homes, as the holder's full name and the member.</summary>
        public static IReadOnlyList<string> HoldingMembers { get; } =
        [
            $"{typeof(AFieldHolder).FullName}.rows",
            $"{typeof(AConstructorParameterHolder).FullName}..ctor",
            $"{typeof(AGenericClassResolvingTheRepository<>).FullName}.SaveAll",
            $"{typeof(AGenericHelper).FullName}.SaveRows",
            $"{typeof(ATypeBesideTheModuleRegistration).FullName}.SaveRows",
        ];

        /// <summary>The homes, which hold the contract and must not be named, and a type that does not hold it at all.</summary>
        public static IReadOnlyList<Type> Homes { get; } =
        [
            typeof(MirrorModule),
            typeof(AMirrorStore),
            typeof(MirrorRepositoryBase<>),
            typeof(AMirrorRowRepository),
            typeof(ACleanHelper),
        ];

        /// <summary>One port per kind of member that takes or returns a filter or a query.</summary>
        public static IReadOnlyList<Type> WaysOfExposingAFilter { get; } =
        [
            typeof(IGenericExpressionPort),
            typeof(IPlainExpressionPort),
            typeof(ILambdaExpressionPort),
            typeof(IQueryablePort),
            typeof(IFuncPort),
            typeof(IActionPort),
            typeof(IFilterThroughAnotherInterfacePort),
        ];

        /// <summary>The members the rule must name, one per filter port, as the full name of the declaring interface and the member.</summary>
        public static IReadOnlyList<string> FilterMembers { get; } =
        [
            $"{typeof(IGenericExpressionPort).FullName}.RowsMatching",
            $"{typeof(IPlainExpressionPort).FullName}.RowsMatching",
            $"{typeof(ILambdaExpressionPort).FullName}.RowsMatching",
            $"{typeof(IQueryablePort).FullName}.AllRows",
            $"{typeof(IFuncPort).FullName}.RowsMatching",
            $"{typeof(IActionPort).FullName}.ForEachRow",
            $"{typeof(IFilterMemberHolder).FullName}.RowsMatching",
        ];

        internal sealed class MirrorRow
        {
            public int Id { get; init; }
        }

        internal sealed class OtherMirrorRow
        {
            public int Id { get; init; }
        }

        internal interface IMirrorRepository<T> where T : class
        {
            void Add(T row);

            Task Save();
        }

        internal interface IDirectBasePort : IMirrorRepository<MirrorRow>
        {
            int CountRows();
        }

        internal interface IMiddlePort : IMirrorRepository<MirrorRow>;

        internal interface IBaseThroughAnotherInterfacePort : IMiddlePort
        {
            int CountRows();
        }

        internal interface ITwoBasesPort : IMirrorRepository<MirrorRow>, IMirrorRepository<OtherMirrorRow>
        {
            int CountRows();
        }

        internal interface IGenericConstraintPort<TRepository> where TRepository : IMirrorRepository<MirrorRow>
        {
            int CountRowsOf(TRepository repository);
        }

        internal interface IGenericExpressionPort
        {
            int RowsMatching(Expression<Func<MirrorRow, bool>> filter);
        }

        internal interface IPlainExpressionPort
        {
            int RowsMatching(Expression filter);
        }

        internal interface ILambdaExpressionPort
        {
            int RowsMatching(LambdaExpression filter);
        }

        internal interface IQueryablePort
        {
            IQueryable<MirrorRow> AllRows();
        }

        internal interface IFuncPort
        {
            int RowsMatching(Func<MirrorRow, bool> filter);
        }

        internal interface IActionPort
        {
            void ForEachRow(Action<MirrorRow> visit);
        }

        internal interface IFilterMemberHolder
        {
            int RowsMatching(Func<MirrorRow, bool> filter);
        }

        internal interface IFilterThroughAnotherInterfacePort : IFilterMemberHolder
        {
            int CountRows();
        }

        internal interface ICleanPort
        {
            void Add(MirrorRow row);

            Task Save();

            int CountRows();
        }
    }
}

namespace Lighthouse.Backend.Tests.Architecture.RolePorts.HolderFixtures
{
    using static RolePortFixtures;

    internal sealed class AFieldHolder(IMirrorRepository<MirrorRow> stored)
    {
        private readonly IMirrorRepository<MirrorRow> rows = stored;

        public Task Save() => rows.Save();
    }

    internal sealed class AConstructorParameterHolder
    {
        public AConstructorParameterHolder(IMirrorRepository<MirrorRow> rows)
        {
            Saved = rows.Save();
        }

        public Task Saved { get; }
    }

    internal static class AGenericClassResolvingTheRepository<TEntity> where TEntity : class
    {
        public static Task SaveAll(IServiceProvider services) => services.GetRequiredService<IMirrorRepository<TEntity>>().Save();
    }

    internal static class AGenericHelper
    {
        public static Task SaveRows<TRow>(IMirrorRepository<TRow> rows) where TRow : class => rows.Save();
    }

    internal abstract class MirrorRepositoryBase<T> : IMirrorRepository<T> where T : class
    {
        private readonly List<T> rows = [];

        public void Add(T row) => rows.Add(row);

        public Task Save() => Task.CompletedTask;
    }

    internal sealed class AMirrorRowRepository : MirrorRepositoryBase<MirrorRow>
    {
        public static Task SaveAlongside(IMirrorRepository<MirrorRow> other) => other.Save();
    }

    internal static class ACleanHelper
    {
        public static int CountRows(IReadOnlyList<MirrorRow> rows) => rows.Count;
    }
}

namespace Lighthouse.Backend.Tests.Architecture.RolePorts.HolderFixtures.Modules.Mirror
{
    using static RolePortFixtures;

    internal static class MirrorModule
    {
        public static IServiceCollection AddMirror(this IServiceCollection services)
            => services.AddScoped<IMirrorRepository<MirrorRow>, AMirrorRowRepository>();
    }

    internal static class ATypeBesideTheModuleRegistration
    {
        public static Task SaveRows(IMirrorRepository<MirrorRow> rows) => rows.Save();
    }
}

namespace Lighthouse.Backend.Tests.Architecture.RolePorts.HolderFixtures.Modules.Mirror.Adapters.Persistence
{
    using static RolePortFixtures;

    internal sealed class AMirrorStore(IMirrorRepository<MirrorRow> rows)
    {
        public Task Save() => rows.Save();
    }
}
