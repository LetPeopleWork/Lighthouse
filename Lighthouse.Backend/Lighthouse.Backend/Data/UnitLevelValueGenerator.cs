using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Lighthouse.Backend.Data
{
    /// <summary>
    /// Fills a reference's level column when the row is added, so the change tracker already holds the whole key of the
    /// unit it names: a unit added in the same save is then written first, and its rows after it.
    /// </summary>
    public sealed class UnitLevelValueGenerator(int level) : ValueGenerator
    {
        public override bool GeneratesTemporaryValues => false;

        protected override object NextValue(EntityEntry entry) => level;
    }
}
