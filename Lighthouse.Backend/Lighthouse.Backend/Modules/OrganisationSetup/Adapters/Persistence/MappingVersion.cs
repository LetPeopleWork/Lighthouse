using System.Globalization;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// The version of a mapping a read answers: the token of each stored level row, by level key. It is opaque to every
    /// caller, which only sends it back with a write.
    /// </summary>
    internal static class MappingVersion
    {
        /// <summary>The version of a connection that has no stored row yet; it still reads as a version, never as empty.</summary>
        public const string NothingStored = "none";

        private const char Separator = ';';

        private const char KeyAndToken = '=';

        public static string Of(IEnumerable<ConnectionLevelMappingRecord> levels)
        {
            var parts = levels
                .OrderBy(level => level.LevelKey)
                .Select(level => $"{KeyOf(level.LevelKey)}{KeyAndToken}{level.ConcurrencyToken.ToString("N", CultureInfo.InvariantCulture)}")
                .ToList();
            return parts.Count == 0 ? NothingStored : string.Join(Separator, parts);
        }

        /// <summary>The key a level's token is written under: the level's number, so a level renamed keeps its key.</summary>
        public static string KeyOf(int levelNumber) => levelNumber.ToString(CultureInfo.InvariantCulture);

        /// <returns>The token sent for each level key, or null when the text is not a version a read answered.</returns>
        public static IReadOnlyDictionary<string, Guid?>? Parse(string version)
        {
            if (version == NothingStored)
            {
                return new Dictionary<string, Guid?>(StringComparer.Ordinal);
            }

            var tokens = new Dictionary<string, Guid?>(StringComparer.Ordinal);
            foreach (var part in version.Split(Separator, StringSplitOptions.RemoveEmptyEntries))
            {
                var pair = part.Split(KeyAndToken);
                if (pair.Length != 2 || !Guid.TryParseExact(pair[1], "N", out var token))
                {
                    return null;
                }

                tokens[pair[0]] = token;
            }

            return tokens.Count == 0 ? null : tokens;
        }
    }
}
