namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>A unit is named by the stored key of its level and its number on that level.</summary>
    public readonly record struct UnitId(string Level, int Number)
    {
        public const string TeamLevel = "Team";

        public const string PortfolioLevel = "Portfolio";

        public bool IsTeam => Level == TeamLevel;

        public bool IsPortfolio => Level == PortfolioLevel;

        public static UnitId ForTeam(int number) => new(TeamLevel, number);

        public static UnitId ForPortfolio(int number) => new(PortfolioLevel, number);
    }
}
