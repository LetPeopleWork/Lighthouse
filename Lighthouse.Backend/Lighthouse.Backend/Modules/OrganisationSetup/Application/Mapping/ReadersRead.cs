namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    public abstract record ReadersRead
    {
        private ReadersRead()
        {
        }

        /// <param name="Units">The units that tick the type, Teams before Portfolios, each by number.</param>
        public sealed record Found(IReadOnlyList<UnitReading> Units) : ReadersRead;

        public sealed record ConnectionNotFound : ReadersRead;

        public sealed record LevelNotFound : ReadersRead;
    }
}
