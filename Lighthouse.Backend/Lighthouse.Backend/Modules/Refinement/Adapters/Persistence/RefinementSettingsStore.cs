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
            // A Team not stored yet has no row, and no number either while the create has not added it, so the record
            // must name it through the Team itself: the save then gives the Team its number and writes its row first.
            if (IsNotStoredYet(team))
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

        private bool IsNotStoredYet(Team team)
            => context.Entry(team).State switch
            {
                EntityState.Added => true,
                EntityState.Detached => team.Id == 0,
                _ => false,
            };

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
