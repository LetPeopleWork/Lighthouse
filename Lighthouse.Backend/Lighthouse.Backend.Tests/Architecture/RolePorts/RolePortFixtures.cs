using System.Linq.Expressions;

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
