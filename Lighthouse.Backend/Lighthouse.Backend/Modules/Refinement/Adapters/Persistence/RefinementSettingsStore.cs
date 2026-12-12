using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Refinement.Application;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Refinement.Adapters.Persistence
{
    /// <remarks>
    /// A save reads a Team's settings, checks them, changes them and answers with them, all in one unit of work, so each
    /// Team's record is read from the database at most once per unit of work: once read, it is kept tracked, and a Team
    /// found without one is remembered as such.
    /// </remarks>
    public sealed class RefinementSettingsStore(LighthouseAppContext context) : IRefinementSettingsStore
    {
        private readonly HashSet<int> readWithoutRecord = [];

        public RefinementSettings? Of(int teamId) => Held(teamId)?.Settings;

        public bool HasRefinementStates(int teamId) => Refines(Of(teamId));

        public IReadOnlySet<int> TeamsWithRefinementStates()
            => Records.AsNoTracking().AsEnumerable().Where(record => Refines(record.Settings)).Select(record => record.TeamId).ToHashSet();

        public void Stage(Team team, RefinementSettings settings)
        {
            // A Team added in this unit of work already has its number but no row yet, so the record must name it
            // through the Team itself for the Team's row to be written first.
            if (context.Entry(team).State == EntityState.Added)
            {
                Records.Add(UnitRefinementSettingsRecord.ForNewTeam(team, settings));
                return;
            }

            if (Held(team.Id) is { } held)
            {
                held.Take(settings);
                return;
            }

            readWithoutRecord.Remove(team.Id);
            Records.Add(UnitRefinementSettingsRecord.For(team.Id, settings));
        }

        private UnitRefinementSettingsRecord? Held(int teamId)
        {
            if (Records.Local.SingleOrDefault(record => record.TeamId == teamId) is { } tracked)
            {
                return tracked;
            }

            if (readWithoutRecord.Contains(teamId))
            {
                return null;
            }

            var read = Records.SingleOrDefault(record => record.TeamId == teamId);
            if (read is null)
            {
                readWithoutRecord.Add(teamId);
            }

            return read;
        }

        private static bool Refines(RefinementSettings? settings) => settings is { States.Count: > 0 };

        private DbSet<UnitRefinementSettingsRecord> Records => context.Set<UnitRefinementSettingsRecord>();
    }
}
