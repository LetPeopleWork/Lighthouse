using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>Maps the units' refresh state beside the module that owns it; the context picks this up from the assembly.</summary>
    public sealed class UnitFetchStateConfiguration : IEntityTypeConfiguration<UnitFetchState>
    {
        public void Configure(EntityTypeBuilder<UnitFetchState> builder)
        {
            builder.ToTable("UnitFetchStates");
            builder.HasKey(state => new { state.LevelId, state.UnitNumber });
            builder.Property(state => state.LevelId).ValueGeneratedNever();
            builder.Property(state => state.UnitNumber).HasColumnName("UnitId").ValueGeneratedNever();
            builder.Property(state => state.Fingerprint).IsRequired();
            builder.HasOne<Unit>().WithOne().HasForeignKey<UnitFetchState>(state => new { state.LevelId, state.UnitNumber }).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
