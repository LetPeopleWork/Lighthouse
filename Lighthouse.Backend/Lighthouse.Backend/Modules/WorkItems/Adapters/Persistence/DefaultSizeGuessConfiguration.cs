using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// Maps the default-size guess beside the module that owns it, so the shared database context never names a Work
    /// Items domain type; the context picks this up from the assembly.
    /// </summary>
    public sealed class DefaultSizeGuessConfiguration : IEntityTypeConfiguration<DefaultSizeGuess>
    {
        public void Configure(EntityTypeBuilder<DefaultSizeGuess> builder)
        {
            builder.ToTable("DefaultSizeGuesses");
            builder.HasKey(guess => guess.PortfolioId);
            builder.Property(guess => guess.PortfolioId).ValueGeneratedNever();
            builder.HasOne(guess => guess.Portfolio).WithOne().HasForeignKey<DefaultSizeGuess>(UnitLevelColumn.For(builder, nameof(DefaultSizeGuess.PortfolioId), LevelId.Portfolio)).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
