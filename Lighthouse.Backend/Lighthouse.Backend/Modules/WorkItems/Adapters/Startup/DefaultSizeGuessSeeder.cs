using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Startup
{
    /// <summary>
    /// Gives every Portfolio a default-size guess record with the values its columns hold, at start. A record whose
    /// columns differ was left behind by a rollback to the previous release, which saved only the columns, so it takes them.
    /// </summary>
    public sealed class DefaultSizeGuessSeeder(LighthouseAppContext context) : ISeeder
    {
        public async Task Seed()
        {
            var portfolios = await context.Portfolios.AsNoTracking().ToListAsync();
            var held = await context.Set<DefaultSizeGuess>().ToDictionaryAsync(guess => guess.PortfolioId);

            foreach (var portfolio in portfolios)
            {
                if (held.TryGetValue(portfolio.Id, out var guess))
                {
                    guess.TakeTheColumnsOf(portfolio);
                    continue;
                }

                context.Set<DefaultSizeGuess>().Add(DefaultSizeGuess.CopiedFrom(portfolio));
            }

            await context.SaveChangesAsync();
        }
    }
}
