using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>Gives every unit added without a number the next one from the <see cref="UnitCounter"/>.</summary>
    public sealed class UnitNumberGenerator : ValueGenerator<int>
    {
        public override bool GeneratesTemporaryValues => false;

        public override int Next(EntityEntry entry)
            => UnitCounter.TakeNext(entry.Context, CancellationToken.None).GetAwaiter().GetResult();

        public override ValueTask<int> NextAsync(EntityEntry entry, CancellationToken cancellationToken = default)
            => new(UnitCounter.TakeNext(entry.Context, cancellationToken));
    }
}
