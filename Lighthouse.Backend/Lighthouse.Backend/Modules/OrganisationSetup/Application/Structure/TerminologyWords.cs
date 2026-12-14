using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>
    /// The eight Terminology words that name the two levels. An entry left empty means its default word, as the
    /// screens have always read it. Portfolio and Feature are empty only for a structure without the level above.
    /// </summary>
    public sealed record TerminologyWords(TermPair Team, TermPair WorkItem, TermPair? Portfolio, TermPair? Feature)
    {
        private const string TeamKey = "team";
        private const string TeamsKey = "teams";
        private const string WorkItemKey = "workItem";
        private const string WorkItemsKey = "workItems";
        private const string PortfolioKey = "portfolio";
        private const string PortfoliosKey = "portfolios";
        private const string FeatureKey = "feature";
        private const string FeaturesKey = "features";

        private const string NoLevelAboveToSeed = "The words of a structure without the level above cannot seed one; seed from the Terminology rows with From.";

        private static readonly string[] TheTeamLevelKeys = [TeamKey, TeamsKey, WorkItemKey, WorkItemsKey];

        private static readonly string[] ThePortfolioLevelKeys = [PortfolioKey, PortfoliosKey, FeatureKey, FeaturesKey];

        private static readonly string[] TheEightKeys = [.. TheTeamLevelKeys, .. ThePortfolioLevelKeys];

        public static bool NamesALevel(string key) => TheEightKeys.Contains(key, StringComparer.Ordinal);

        /// <summary>Only the leaf level and level 2 have Terminology rows; a level added later is named by the structure alone.</summary>
        public static bool HasRowsFor(LevelId level) => level == LevelId.Team || level == LevelId.Portfolio;

        /// <summary>The four keys whose Terminology rows name the given level, its unit and its item.</summary>
        public static IReadOnlyList<string> KeysOf(LevelId level)
        {
            if (level == LevelId.Team)
            {
                return TheTeamLevelKeys;
            }

            return level == LevelId.Portfolio
                ? ThePortfolioLevelKeys
                : throw new ArgumentOutOfRangeException(nameof(level), level, $"Only the levels {LevelId.Team} and {LevelId.Portfolio} have Terminology rows.");
        }

        public static TerminologyWords From(IEnumerable<TerminologyEntry> entries)
        {
            var byKey = entries.Where(entry => NamesALevel(entry.Key)).ToDictionary(entry => entry.Key, WordOf, StringComparer.Ordinal);

            var missing = TheEightKeys.Where(key => !byKey.ContainsKey(key)).ToList();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    $"The Terminology rows [{string.Join(", ", missing)}] are missing, so the levels cannot be named. "
                    + "They are written by the Terminology seeder, which runs before the levels are built; start the application again so it seeds them.");
            }

            return new TerminologyWords(
                new TermPair(byKey[TeamKey], byKey[TeamsKey]),
                new TermPair(byKey[WorkItemKey], byKey[WorkItemsKey]),
                new TermPair(byKey[PortfolioKey], byKey[PortfoliosKey]),
                new TermPair(byKey[FeatureKey], byKey[FeaturesKey]));
        }

        public static TerminologyWords Of(OrganisationStructure structure)
        {
            var team = structure.Levels.Single(level => level.Id == LevelId.Team);
            var portfolio = structure.Levels.SingleOrDefault(level => level.Id == LevelId.Portfolio);
            return new TerminologyWords(team.UnitName, team.ItemName, portfolio?.UnitName, portfolio?.ItemName);
        }

        /// <summary>
        /// The words a level above is added back with: the default words of its four rows, whatever the rows were
        /// set to before it was removed.
        /// </summary>
        public static LevelNames SeededLevelAbove(IEnumerable<TerminologyEntry> entries)
        {
            var defaults = entries.Where(entry => ThePortfolioLevelKeys.Contains(entry.Key, StringComparer.Ordinal))
                .ToDictionary(entry => entry.Key, entry => entry.DefaultValue, StringComparer.Ordinal);

            var missing = ThePortfolioLevelKeys.Where(key => !defaults.ContainsKey(key)).ToList();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    $"The Terminology rows [{string.Join(", ", missing)}] are missing, so the level above cannot be added with its seeded words. "
                    + "They are written by the Terminology seeder; start the application again so it seeds them, then add the level again.");
            }

            return new LevelNames(defaults[PortfolioKey], defaults[PortfoliosKey], defaults[FeatureKey], defaults[FeaturesKey]);
        }

        /// <summary>
        /// The word an entry is answered with; only the eight level keys have one, and the keys of a level the
        /// structure does not hold have none.
        /// </summary>
        public string? WordFor(string key) => key switch
        {
            TeamKey => Team.Singular,
            TeamsKey => Team.Plural,
            WorkItemKey => WorkItem.Singular,
            WorkItemsKey => WorkItem.Plural,
            PortfolioKey => Portfolio?.Singular,
            PortfoliosKey => Portfolio?.Plural,
            FeatureKey => Feature?.Singular,
            FeaturesKey => Feature?.Plural,
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, $"Only the keys [{string.Join(", ", TheEightKeys)}] name a level; ask NamesALevel first."),
        };

        public OrganisationStructure SeedTheStructure()
            => OrganisationStructure.Seed(
                Team,
                WorkItem,
                Portfolio ?? throw new InvalidOperationException(NoLevelAboveToSeed),
                Feature ?? throw new InvalidOperationException(NoLevelAboveToSeed));

        private static string WordOf(TerminologyEntry entry)
            => string.IsNullOrWhiteSpace(entry.Value) ? entry.DefaultValue : entry.Value;
    }
}
