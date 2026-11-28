namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>A unit is named by the stored key of its level and its number on that level.</summary>
    public readonly record struct UnitId(string Level, int Number)
    {
        public static UnitId ForTeam(int number) => new("Team", number);

        public static UnitId ForPortfolio(int number) => new("Portfolio", number);
    }
}
