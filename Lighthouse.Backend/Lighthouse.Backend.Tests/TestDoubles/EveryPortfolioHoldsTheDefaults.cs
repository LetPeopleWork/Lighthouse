using System.Collections;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>Answers every Portfolio's default-size guess with the defaults of a new Portfolio, for list tests that hold no database.</summary>
    public sealed class EveryPortfolioHoldsTheDefaults : IReadOnlyDictionary<UnitId, DefaultSizeGuessValues>
    {
        private static readonly DefaultSizeGuessValues Defaults = SizeGuessFromTheColumns.ColumnsOf(new Portfolio());

        public DefaultSizeGuessValues this[UnitId key] => Defaults;

        public IEnumerable<UnitId> Keys => [];

        public IEnumerable<DefaultSizeGuessValues> Values => [];

        public int Count => 0;

        public bool ContainsKey(UnitId key) => true;

        public bool TryGetValue(UnitId key, out DefaultSizeGuessValues value)
        {
            value = Defaults;
            return true;
        }

        public IEnumerator<KeyValuePair<UnitId, DefaultSizeGuessValues>> GetEnumerator() => Enumerable.Empty<KeyValuePair<UnitId, DefaultSizeGuessValues>>().GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
