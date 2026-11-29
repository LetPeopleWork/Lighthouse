using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Startup
{
    /// <summary>
    /// Gives every Team a capacity record with the values the Team holds today, at start. A record whose Team columns
    /// differ was left behind by a rollback to the previous release, which saved only the columns, so it takes them.
    /// </summary>
    public sealed class LeafCapacitySeeder(LighthouseAppContext context) : ISeeder
    {
        public async Task Seed()
        {
            var teams = await context.Teams.AsNoTracking().ToListAsync();
            var held = await context.LeafCapacities.ToDictionaryAsync(capacity => capacity.TeamId);

            foreach (var team in teams)
            {
                if (held.TryGetValue(team.Id, out var capacity))
                {
                    capacity.TakeTheColumnsOf(team);
                }
                else
                {
                    context.LeafCapacities.Add(LeafCapacity.CopiedFrom(team));
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
