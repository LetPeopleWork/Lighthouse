namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>
    /// How many levels the licence allows the organisation to hold. The application turns the licence's answer into
    /// one of these, so the structure counts its levels without reading Licensing.
    /// </summary>
    public sealed record LevelAllowance
    {
        private const int LevelsWithoutPremium = 2;

        private readonly int? most;

        private LevelAllowance(int? most)
        {
            this.most = most;
        }

        public static LevelAllowance TwoLevels { get; } = new(LevelsWithoutPremium);

        public static LevelAllowance AnyNumber { get; } = new(most: null);

        public bool Admits(int levelCount) => most is not { } limit || levelCount <= limit;
    }
}
