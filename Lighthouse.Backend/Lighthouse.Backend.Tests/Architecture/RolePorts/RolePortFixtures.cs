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

        internal interface ICleanPort
        {
            void Add(MirrorRow row);

            Task Save();

            int CountRows();
        }
    }
}
